using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Application.UseCases.BudgetConfig.GetBudgetSettings.Contracts;

public record GetBudgetSettingsQuery(Guid BusinessId);

/// <summary>Configurações do orçamento + condições comerciais padrão (tela Configurações › Orçamento).</summary>
public record GetBudgetSettingsResult(
    string? FooterText,
    string? Motto,
    bool ShowAdditionalAmount,
    bool ShowMaterialCost,
    bool ShowDiscount,
    bool AllowServicePriceChange,
    bool AllowServiceDescriptionChange,
    CommercialTermsDto CommercialTerms,
    /// <summary>Organiza o orçamento em divisões (ambientes, seções, etapas…).</summary>
    bool UseSections = false,
    /// <summary>Termo da divisão, no singular.</summary>
    string SectionLabel = BudgetSettings.DefaultSectionLabel,
    /// <summary>Casas decimais mínimas das quantidades (1 a 3). Null = automático.</summary>
    int? QuantityDecimals = null
);

public record CommercialTermsDto(
    int Validity,
    string ValidityUnit,
    decimal Payment,
    string PaymentType,
    string? Notes
);
