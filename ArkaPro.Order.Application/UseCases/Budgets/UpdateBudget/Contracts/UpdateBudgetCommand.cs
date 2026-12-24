using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Contracts;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Application.UseCases.Budgets.UpdateBudget.Contracts;

public record UpdateBudgetCommand(
    Guid Id,
    Guid BusinessId,
    Guid ClientId,
    DateTime? IssueDate,
    DateTime? ValidUntil,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    string? Description,
    List<UpdateBudgetItemDto> Items,
    decimal? TotalMaterialCost = null,
    bool MaterialCostPassedThrough = false,
    bool ShowAdditionalAmount = false,
    bool ShowMaterialValues = false,
    bool EnableLinkApproval = false,
    bool ServiceAtClientAddress = false,
    BudgetServiceAddressDto? ServiceAddress = null,
    decimal? ServiceDistanceKm = null,
    /// <summary>
    /// Validade e forma de pagamento deste orçamento. A emissão é SEMPRE definida pelo
    /// servidor (hoje, horário de Brasília) e a validade é contada a partir dela.
    /// Nulo = condições comerciais padrão da empresa.
    /// </summary>
    BudgetTermsDto? Terms = null,
    /// <summary>% de acréscimo sobre a M.O. que gerou <c>AdditionalAmount</c>.</summary>
    decimal? AdditionalPercent = null
);

public record UpdateBudgetItemDto(
    Guid ServiceId,
    decimal Quantity,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    string? Description,
    List<UpdateBudgetItemMaterialDto> Materials,
    int SortOrder = 0,
    /// <summary>
    /// Preço unitário usado só neste orçamento. Nulo = preço atual do cadastro do serviço.
    /// O cadastro do serviço nunca é alterado; o valor fica gravado no item (snapshot).
    /// </summary>
    decimal? UnitPrice = null,
    /// <summary>Nome da divisão (ambiente, seção…). Obrigatório quando o orçamento é dividido.</summary>
    string? SectionName = null
);

public record UpdateBudgetItemMaterialDto(
    Guid? MaterialId,
    string Name,
    decimal UnitPrice,
    decimal Quantity,
    MaterialSourceType MaterialSourceType
);

public record UpdateBudgetBody(
    Guid ClientId,
    DateTime? IssueDate,
    DateTime? ValidUntil,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    string? Description,
    List<UpdateBudgetItemBody> Items,
    decimal? TotalMaterialCost = null,
    bool MaterialCostPassedThrough = false,
    bool ShowAdditionalAmount = false,
    bool ShowMaterialValues = false,
    bool EnableLinkApproval = false,
    bool ServiceAtClientAddress = false,
    BudgetServiceAddressDto? ServiceAddress = null,
    decimal? ServiceDistanceKm = null,
    /// <summary>
    /// Validade e forma de pagamento deste orçamento. A emissão é SEMPRE definida pelo
    /// servidor (hoje, horário de Brasília) e a validade é contada a partir dela.
    /// Nulo = condições comerciais padrão da empresa.
    /// </summary>
    BudgetTermsDto? Terms = null,
    /// <summary>% de acréscimo sobre a M.O. que gerou <c>AdditionalAmount</c>.</summary>
    decimal? AdditionalPercent = null
);

public record UpdateBudgetItemBody(
    Guid ServiceId,
    decimal Quantity,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    string? Description,
    List<UpdateBudgetItemMaterialBody> Materials,
    int SortOrder = 0,
    /// <summary>
    /// Preço unitário usado só neste orçamento. Nulo = preço atual do cadastro do serviço.
    /// O cadastro do serviço nunca é alterado; o valor fica gravado no item (snapshot).
    /// </summary>
    decimal? UnitPrice = null,
    /// <summary>Nome da divisão (ambiente, seção…). Obrigatório quando o orçamento é dividido.</summary>
    string? SectionName = null
);

public record UpdateBudgetItemMaterialBody(
    Guid? MaterialId,
    string Name,
    decimal UnitPrice,
    decimal Quantity,
    MaterialSourceType MaterialSourceType
);

public record UpdateBudgetResult(Guid Id);
