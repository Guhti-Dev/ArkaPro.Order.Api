using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Domain.Entity.Budget;

/// <summary>
/// Configurações do orçamento da empresa (1 por empresa): textos e o que o
/// formulário de criar/editar orçamento mostra ou permite alterar.
/// </summary>
public class BudgetSettings
{
    public const int FooterTextMaxLength = 500;
    public const int MottoMaxLength      = 150;
    public const int SectionLabelMaxLength = 30;
    public const string DefaultSectionLabel = "Seção";

    public Guid Id { get; private set; }
    public Guid BusinessId { get; private set; }

    /// <summary>Rodapé padrão. Copiado para cada orçamento na criação (snapshot).</summary>
    public string? FooterText { get; private set; }

    /// <summary>Frase da empresa exibida perto da logo. Marca da empresa: lida ao vivo, não é snapshot.</summary>
    public string? Motto { get; private set; }

    public bool ShowAdditionalAmount { get; private set; } = true;
    public bool ShowMaterialCost { get; private set; } = true;
    public bool ShowDiscount { get; private set; } = true;

    /// <summary>Quando false, o orçamento usa o preço do cadastro do serviço.</summary>
    public bool AllowServicePriceChange { get; private set; } = true;

    /// <summary>Quando false, o orçamento usa a descrição do cadastro do serviço.</summary>
    public bool AllowServiceDescriptionChange { get; private set; } = true;

    /// <summary>Organiza o orçamento em divisões (ambientes, seções, etapas…).</summary>
    public bool UseSections { get; private set; }

    /// <summary>Termo da divisão, no singular ("Ambiente", "Etapa", …).</summary>
    public string SectionLabel { get; private set; } = DefaultSectionLabel;

    /// <summary>
    /// Casas decimais mínimas das quantidades no orçamento (1 a 3). Null = automático
    /// (10 · 2,5 · 1,25). Só apresentação: lida ao vivo, não é snapshot.
    /// </summary>
    public int? QuantityDecimals { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private BudgetSettings() { }

    public static BudgetSettings Create(Guid businessId) => new()
    {
        Id         = Guid.NewGuid(),
        BusinessId = businessId,
        CreatedAt  = DateTime.UtcNow,
    };

    public void Update(
        string? footerText,
        string? motto,
        bool showAdditionalAmount,
        bool showMaterialCost,
        bool showDiscount,
        bool allowServicePriceChange,
        bool allowServiceDescriptionChange,
        bool useSections,
        string? sectionLabel,
        int? quantityDecimals = null)
    {
        if (quantityDecimals is < 1 or > 3)
            throw new DomainException("As casas decimais das quantidades devem ser automáticas ou de 1 a 3.");
        var footer = Clean(footerText);
        var phrase = Clean(motto);
        if (footer?.Length > FooterTextMaxLength)
            throw new DomainException($"O rodapé deve ter no máximo {FooterTextMaxLength} caracteres.");
        if (phrase?.Length > MottoMaxLength)
            throw new DomainException($"A frase deve ter no máximo {MottoMaxLength} caracteres.");
        var label = Clean(sectionLabel) ?? DefaultSectionLabel;
        if (label.Length > SectionLabelMaxLength)
            throw new DomainException($"O nome da divisão deve ter no máximo {SectionLabelMaxLength} caracteres.");

        FooterText                    = footer;
        Motto                         = phrase;
        ShowAdditionalAmount          = showAdditionalAmount;
        ShowMaterialCost              = showMaterialCost;
        ShowDiscount                  = showDiscount;
        AllowServicePriceChange       = allowServicePriceChange;
        AllowServiceDescriptionChange = allowServiceDescriptionChange;
        UseSections                   = useSections;
        SectionLabel                  = label;
        QuantityDecimals              = quantityDecimals;
        UpdatedAt                     = DateTime.UtcNow;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
