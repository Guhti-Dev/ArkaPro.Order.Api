using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Application.UseCases.BudgetConfig.UpsertBudgetSettings.Contracts;

public record UpsertBudgetSettingsCommand(
    Guid BusinessId,
    string? FooterText,
    string? Motto,
    bool ShowAdditionalAmount,
    bool ShowMaterialCost,
    bool ShowDiscount,
    bool AllowServicePriceChange,
    bool AllowServiceDescriptionChange,
    int Validity,
    ValidityUnit ValidityUnit,
    decimal Payment,
    PaymentType PaymentType,
    string? Notes,
    bool UseSections = false,
    string? SectionLabel = null,
    int? QuantityDecimals = null
);

public record UpsertBudgetSettingsBody(
    string? FooterText,
    string? Motto,
    bool ShowAdditionalAmount,
    bool ShowMaterialCost,
    bool ShowDiscount,
    bool AllowServicePriceChange,
    bool AllowServiceDescriptionChange,
    CommercialTermsBody CommercialTerms,
    /// <summary>Organiza o orçamento em divisões (ambientes, seções, etapas…).</summary>
    bool UseSections = false,
    /// <summary>Termo da divisão, no singular. Vazio = "Seção".</summary>
    string? SectionLabel = null,
    /// <summary>Casas decimais mínimas das quantidades (1 a 3). Null = automático.</summary>
    int? QuantityDecimals = null
);

public record CommercialTermsBody(
    int Validity,
    ValidityUnit ValidityUnit,
    decimal Payment,
    PaymentType PaymentType,
    string? Notes
);
