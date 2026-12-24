using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Domain.Entity.Budget;

/// <summary>
/// Divisão do orçamento cadastrada pela empresa (ambiente, seção, etapa… — o termo
/// vem das configurações). Ex.: "Sala", "Banheiro social". Nasce ao salvar um
/// orçamento que a usa; cada item guarda o nome como estava (snapshot), então
/// renomear ou excluir aqui não altera orçamentos já emitidos.
/// </summary>
public class BudgetSection
{
    public const int NameMaxLength = 60;

    /// <summary>
    /// Grupo dos serviços sem divisão num orçamento dividido. Não é cadastrado (é a
    /// ausência de divisão), por isso o nome é reservado.
    /// </summary>
    public const string GeneralGroup = "Geral";

    public Guid Id { get; private set; }
    public Guid BusinessId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>Nome normalizado (sem acento, minúsculo, espaços únicos): unicidade e busca.</summary>
    public string SearchKey { get; private set; } = string.Empty;

    /// <summary>
    /// A divisão "Geral" da empresa (uma por empresa, criada pelo sistema): itens sem divisão
    /// apontam para ela e preferências de material nela valem para todas as divisões.
    /// Não aparece na lista de divisões, não é renomeada nem excluída.
    /// </summary>
    public bool IsGeneral { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private BudgetSection() { }

    public static BudgetSection Create(Guid businessId, string name)
    {
        var clean = CleanName(name);
        return new BudgetSection
        {
            Id         = Guid.NewGuid(),
            BusinessId = businessId,
            Name       = clean,
            SearchKey  = Normalize(clean),
            CreatedAt  = DateTime.UtcNow,
        };
    }

    /// <summary>A divisão "Geral" da empresa (o nome reservado não passa por <see cref="CleanName"/>).</summary>
    public static BudgetSection CreateGeneral(Guid businessId) => new()
    {
        Id         = Guid.NewGuid(),
        BusinessId = businessId,
        Name       = GeneralGroup,
        SearchKey  = Normalize(GeneralGroup),
        IsGeneral  = true,
        CreatedAt  = DateTime.UtcNow,
    };

    public void Rename(string name)
    {
        if (IsGeneral) throw new DomainException($"\"{GeneralGroup}\" é a divisão padrão e não pode ser renomeada.");
        var clean = CleanName(name);
        Name      = clean;
        SearchKey = Normalize(clean);
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>Nome como exibido: sem espaços sobrando. Lança se vazio ou longo demais.</summary>
    public static string CleanName(string? name)
    {
        var clean = Regex.Replace(name ?? string.Empty, @"\s+", " ").Trim();
        if (clean.Length == 0)
            throw new DomainException("Informe o nome.");
        if (clean.Length > NameMaxLength)
            throw new DomainException($"O nome deve ter no máximo {NameMaxLength} caracteres.");
        if (Normalize(clean) == Normalize(GeneralGroup))
            throw new DomainException($"\"{GeneralGroup}\" é reservado para os serviços sem divisão. Use outro nome.");
        return clean;
    }

    /// <summary>"  Banheiro   Social " → "banheiro social"; "Cozinha Gourmét" → "cozinha gourmet".</summary>
    public static string Normalize(string? name)
    {
        var collapsed = Regex.Replace(name ?? string.Empty, @"\s+", " ").Trim().ToLowerInvariant();
        var sb = new StringBuilder(collapsed.Length);
        foreach (var ch in collapsed.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
