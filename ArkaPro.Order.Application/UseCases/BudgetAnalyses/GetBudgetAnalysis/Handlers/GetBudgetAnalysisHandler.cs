using System.Text.Json;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.Common;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.GetBudgetAnalysis.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.GetBudgetAnalysis.Interfaces;

namespace ArkaPro.Order.Application.UseCases.BudgetAnalyses.GetBudgetAnalysis.Handlers;

/// <summary>
/// Status da análise (o front consulta a cada poucos segundos) e, quando pronta, a sugestão.
/// Os dados vêm da API de IA; as URLs dos arquivos são montadas aqui (o R2 é deste backend).
/// Só entra no cache depois de concluída ou com falha — estados finais, que não mudam mais.
/// </summary>
public class GetBudgetAnalysisHandler : IGetBudgetAnalysisHandler
{
    private const string Completed = "Completed";
    private const string Failed    = "Failed";

    private readonly IAiGateway _ai;
    private readonly IStorageService _storage;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;

    public GetBudgetAnalysisHandler(IAiGateway ai, IStorageService storage, ICacheService cache, CacheKeys keys)
    {
        _ai      = ai;
        _storage = storage;
        _cache   = cache;
        _keys    = keys;
    }

    public async Task<GetBudgetAnalysisResult> HandleAsync(GetBudgetAnalysisQuery query, CancellationToken cancellationToken = default)
    {
        // A chave leva a empresa: outra empresa nunca lê esta entrada
        var key = await _keys.ForBusinessAsync(query.BusinessId, "budget-analysis", new { query.Id }, cancellationToken);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.BudgetDetail,
            result => result.Status is Completed or Failed,
            cancellationToken);
    }

    private async Task<GetBudgetAnalysisResult> LoadAsync(GetBudgetAnalysisQuery query, CancellationToken cancellationToken)
    {
        var analysis = await _ai.GetBudgetAnalysisAsync(query.Id, query.BusinessId, cancellationToken);

        var suggestion = analysis.Result is { ValueKind: JsonValueKind.Object } json
            ? json.Deserialize<BudgetAnalysisSuggestion>(BudgetAnalysisSuggestion.Json)
            : null;

        return new GetBudgetAnalysisResult(
            analysis.Id,
            analysis.Status,
            analysis.Instruction,
            analysis.Error,
            suggestion,
            analysis.Files.Select(f => new BudgetAnalysisFileDto(f.FileName, f.ContentType, _storage.GetUrl(f.StorageKey))).ToList(),
            analysis.CreatedAt);
    }
}
