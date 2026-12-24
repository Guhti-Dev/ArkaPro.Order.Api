using System.Security.Cryptography;
using System.Text;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Interfaces;
using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Handlers;

/// <summary>
/// Recebe plantas/imagens + instrução, guarda os arquivos no R2 e entrega a análise à API de
/// IA (arkapro-ia-api), que processa em segundo plano. O mesmo pedido (mesmos arquivos e
/// instrução) nos últimos 30 dias reaproveita o resultado — conferido ANTES do upload.
/// </summary>
public class CreateBudgetAnalysisHandler : ICreateBudgetAnalysisHandler
{
    public const long MaxFileBytes = 20L * 1024 * 1024;
    public const int MaxFiles = 5;
    public const int InstructionMaxLength = 1000;

    /// <summary>Tipos que a IA lê. Extensão definida aqui (não confia no nome do arquivo).</summary>
    private static readonly Dictionary<string, string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        ["application/pdf"] = ".pdf",
        ["image/png"]       = ".png",
        ["image/jpeg"]      = ".jpg",
        ["image/webp"]      = ".webp",
    };

    private readonly IAiGateway _ai;
    private readonly IStorageService _storage;
    private readonly IFeatureGate _features;

    public CreateBudgetAnalysisHandler(IAiGateway ai, IStorageService storage, IFeatureGate features)
    {
        _ai       = ai;
        _storage  = storage;
        _features = features;
    }

    public async Task<CreateBudgetAnalysisResult> HandleAsync(CreateBudgetAnalysisCommand command, CancellationToken cancellationToken = default)
    {
        // Liga/desliga pelo painel de gerenciamento (chave geral, plano ou exceção do cliente)
        if (!await _features.IsEnabledAsync(command.BusinessId, FeatureKeys.AiBudgetAnalysis, cancellationToken))
            throw new DomainException("O orçamento com IA não está disponível no seu plano.");

        var instruction = command.Instruction?.Trim() ?? string.Empty;
        if (instruction.Length == 0)
            throw new DomainException("Diga o que a IA deve orçar (ex.: \"orçamento de forro para esta planta\").");
        if (instruction.Length > InstructionMaxLength)
            throw new DomainException($"A instrução deve ter no máximo {InstructionMaxLength} caracteres.");

        if (command.Files.Count == 0)
            throw new DomainException("Envie pelo menos uma planta ou imagem.");
        if (command.Files.Count > MaxFiles)
            throw new DomainException($"Envie no máximo {MaxFiles} arquivos por análise.");
        foreach (var file in command.Files)
        {
            if (!Allowed.ContainsKey(file.ContentType) || !MatchesSignature(file))
                throw new DomainException($"\"{file.FileName}\": envie PDF, PNG, JPG ou WEBP.");
            if (file.Data.Length > MaxFileBytes)
                throw new DomainException($"\"{file.FileName}\" passa de {MaxFileBytes / 1024 / 1024} MB.");
        }

        // Pedido igual já analisado → devolve pronto; senão a IA confere o limite do mês
        var cacheKey = CacheKey(command);
        var check = await _ai.CheckBudgetAnalysisAsync(command.BusinessId, cacheKey, instruction, cancellationToken);
        if (check.ReusedId is { } reusedId)
            return new CreateBudgetAnalysisResult(reusedId, check.Status ?? "Completed", Reused: true);

        var analysisId = Guid.NewGuid();
        var uploaded = new List<AiAnalysisFile>();
        try
        {
            foreach (var file in command.Files)
            {
                var key = BudgetAnalysisFileKey.Create(command.BusinessId, analysisId, Allowed[file.ContentType]);
                using var stream = new MemoryStream(file.Data, writable: false);
                await _storage.UploadAsync(stream, key, file.ContentType.ToLowerInvariant(), cancellationToken);
                var name = file.FileName.Length > 200 ? file.FileName[..200] : file.FileName;
                uploaded.Add(new AiAnalysisFile(key, name, file.ContentType.ToLowerInvariant(), file.Data.Length));
            }

            var created = await _ai.CreateBudgetAnalysisAsync(new AiCreateAnalysis(
                analysisId, command.BusinessId, command.OperationalUnitId, command.UserId, instruction, cacheKey, uploaded),
                cancellationToken);

            // Outro pedido igual terminou entre a conferência e agora: os arquivos enviados sobram
            if (created.Reused) await DeleteQuietlyAsync(uploaded);
            return new CreateBudgetAnalysisResult(created.Id, created.Status, created.Reused);
        }
        catch
        {
            // Não deixa arquivo órfão no storage se a IA não recebeu a análise
            await DeleteQuietlyAsync(uploaded);
            throw;
        }
    }

    private async Task DeleteQuietlyAsync(IEnumerable<AiAnalysisFile> files)
    {
        foreach (var file in files)
            try { await _storage.DeleteAsync(file.StorageKey, CancellationToken.None); } catch { /* melhor esforço */ }
    }

    /// <summary>Confere a assinatura do arquivo (não basta o Content-Type do navegador).</summary>
    private static bool MatchesSignature(BudgetAnalysisUpload file)
    {
        var d = file.Data;
        return file.ContentType.ToLowerInvariant() switch
        {
            "application/pdf" => d.Length > 4 && d[0] == 0x25 && d[1] == 0x50 && d[2] == 0x44 && d[3] == 0x46,           // %PDF
            "image/png"       => d.Length > 8 && d[0] == 0x89 && d[1] == 0x50 && d[2] == 0x4E && d[3] == 0x47,           // .PNG
            "image/jpeg"      => d.Length > 3 && d[0] == 0xFF && d[1] == 0xD8 && d[2] == 0xFF,
            "image/webp"      => d.Length > 12 && d[0] == 0x52 && d[1] == 0x49 && d[8] == 0x57 && d[9] == 0x45,         // RIFF....WEBP
            _ => false,
        };
    }

    private static string CacheKey(CreateBudgetAnalysisCommand command)
    {
        var sb = new StringBuilder();
        sb.Append(command.OperationalUnitId).Append('|')
          .Append(string.Join(' ', command.Instruction.Trim().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)));
        foreach (var file in command.Files)
            sb.Append('|').Append(Convert.ToHexString(SHA256.HashData(file.Data)));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }
}
