using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Contracts;

public record CreateBudgetCommand(
    Guid OperationalUnitId,
    Guid BusinessId,
    Guid ClientId,
    DateTime? IssueDate,
    DateTime? ValidUntil,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    string? Description,
    BudgetStatus? InitialStatus,
    List<CreateBudgetItemDto> Items,
    decimal? TotalMaterialCost = null,
    bool MaterialCostPassedThrough = false,
    bool ShowAdditionalAmount = false,
    bool ShowMaterialValues = false,
    bool EnableLinkApproval = false,
    // Endereço do serviço: quando <see cref="ServiceAtClientAddress"/> é true,
    // o handler copia o endereço principal do cliente (snapshot). Quando false,
    // o handler usa <see cref="ServiceAddress"/> — que deve estar preenchido
    // nesse caso. Quando ambos forem null/false, o orçamento fica sem endereço.
    bool ServiceAtClientAddress = false,
    BudgetServiceAddressDto? ServiceAddress = null,
    // Distância calculada client-side (front chama /calculate-distance e manda
    // aqui). Backend NÃO recalcula automaticamente pra evitar latência extra +
    // custo da API a cada save. Null quando ainda não foi calculado.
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

/// <summary>
/// Condições do orçamento: validade (valor + unidade) e forma de pagamento
/// (valor lido conforme o tipo: % de entrada, nº de parcelas ou sinal em R$).
/// </summary>
public record BudgetTermsDto(
    int Validity,
    ValidityUnit ValidityUnit,
    decimal? Payment,
    PaymentType? PaymentType
);

/// <summary>Dados do endereço onde o serviço será executado (snapshot).</summary>
public record BudgetServiceAddressDto(
    string? PostalCode,
    string? PublicPlace,
    string? Number,
    string? Complement,
    string? Neighborhood,
    string? City,
    string? State,
    string? Country
);

public record CreateBudgetItemDto(
    Guid ServiceId,
    decimal Quantity,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    string? Description,
    List<CreateBudgetItemMaterialDto> Materials,
    int SortOrder = 0,
    /// <summary>
    /// Preço unitário usado só neste orçamento. Nulo = preço atual do cadastro do serviço.
    /// O cadastro do serviço nunca é alterado; o valor fica gravado no item (snapshot).
    /// </summary>
    decimal? UnitPrice = null,
    /// <summary>Nome da divisão (ambiente, seção…). Obrigatório quando o orçamento é dividido.</summary>
    string? SectionName = null
);

public record CreateBudgetItemMaterialDto(
    Guid? MaterialId,
    string Name,
    decimal UnitPrice,
    decimal Quantity,
    MaterialSourceType MaterialSourceType
);

public record CreateBudgetBody(
    Guid ClientId,
    DateTime? IssueDate,
    DateTime? ValidUntil,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    string? Description,
    string? Status,
    List<CreateBudgetItemBody> Items,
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

public record CreateBudgetItemBody(
    Guid ServiceId,
    decimal Quantity,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    string? Description,
    List<CreateBudgetItemMaterialBody> Materials,
    int SortOrder = 0,
    /// <summary>
    /// Preço unitário usado só neste orçamento. Nulo = preço atual do cadastro do serviço.
    /// O cadastro do serviço nunca é alterado; o valor fica gravado no item (snapshot).
    /// </summary>
    decimal? UnitPrice = null,
    /// <summary>Nome da divisão (ambiente, seção…). Obrigatório quando o orçamento é dividido.</summary>
    string? SectionName = null
);

public record CreateBudgetItemMaterialBody(
    Guid? MaterialId,
    string Name,
    decimal UnitPrice,
    decimal Quantity,
    MaterialSourceType MaterialSourceType
);

// SecureCode propositalmente NÃO está aqui — é segredo do cliente, vai
// apenas por email. Ver BudgetSecureCodeNotifier.
public record CreateBudgetResult(Guid Id, string Number, decimal Total, string Status);
