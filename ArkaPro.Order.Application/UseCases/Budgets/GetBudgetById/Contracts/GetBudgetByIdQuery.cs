namespace ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Contracts;

public record GetBudgetByIdQuery(Guid Id, Guid? BusinessId = null, bool UsePublicId = false, string? SecureCode = null);

public record GetBudgetByIdResult(
    Guid Id,
    Guid PublicId,
    string Number,
    string Status,
    DateTime IssueDate,
    DateTime ValidUntil,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    decimal Total,
    decimal? TotalMaterialCost,
    bool MaterialCostPassedThrough,
    decimal Profit,
    bool ShowAdditionalAmount,
    bool ShowMaterialValues,
    string? Description,
    DateTime CreatedAt,
    bool EnableLinkApproval,
    // SecureCode propositalmente NÃO está na response — é segredo do cliente.
    // O prestador autenticado também não vê o código (vai por email).
    bool ServiceAtClientAddress,
    BudgetServiceAddressDetailDto? ServiceAddress,
    decimal? ServiceDistanceKm,
    BudgetClientDto Client,
    BudgetBusinessDto Business,
    List<BudgetItemDetailDto> Items,
    // Condições congeladas no orçamento. Pagamento é nulo em orçamentos antigos.
    int? Validity = null,
    string? ValidityUnit = null,
    decimal? Payment = null,
    string? PaymentType = null,
    decimal? AdditionalPercent = null,
    /// <summary>Termo das divisões deste orçamento ("Ambiente"…). Null = sem divisões.</summary>
    string? SectionLabel = null,
    /// <summary>Casas decimais mínimas das quantidades (configuração atual da empresa). Null = automático.</summary>
    int? QuantityDecimals = null
);

public record BudgetServiceAddressDetailDto(
    string? PostalCode,
    string? PublicPlace,
    string? Number,
    string? Complement,
    string? Neighborhood,
    string? City,
    string? State,
    string? Country
);

public record BudgetClientDto(
    Guid Id,
    string Name,
    string? Phone,
    string? Email,
    string? Document,
    string? DocumentType,
    string? AddressLine,
    string? City,
    string? State,
    string? PostalCode
);

public record BudgetBusinessDto(
    Guid Id,
    string Name,
    string Type,
    string? TaxRegime,
    string? Document,
    string? DocumentType,
    string? Phone,
    string? Email,
    string? Street,
    string? AddressNumber,
    string? Complement,
    string? Neighborhood,
    string? City,
    string? State,
    string? PostalCode,
    /// <summary>Rodapé gravado neste orçamento (snapshot das configurações).</summary>
    string? FooterText,
    /// <summary>Logo atual da empresa (marca da empresa: sempre ao vivo).</summary>
    string? LogoUrl,
    /// <summary>Frase atual da empresa (marca da empresa: sempre ao vivo).</summary>
    string? Motto = null
);

public record BudgetItemDetailDto(
    Guid Id,
    Guid ServiceId,
    string ServiceName,
    string UnitOfMeasureSymbol,
    decimal UnitPrice,
    decimal Quantity,
    decimal TotalPrice,
    decimal DiscountAmount,
    decimal AdditionalAmount,
    decimal FinalPrice,
    string? Description,
    int SortOrder,
    List<BudgetMaterialDetailDto> Materials,
    /// <summary>Imagem atual do serviço (ilustração, lida ao vivo como a logo). Null = sem imagem.</summary>
    string? ServiceImageUrl = null,
    /// <summary>Nome da divisão gravado no item (snapshot). Null = sem divisão.</summary>
    string? SectionName = null
);

public record BudgetMaterialDetailDto(
    Guid Id,
    Guid? MaterialId,
    string Name,
    decimal UnitPrice,
    decimal Quantity,
    decimal TotalPrice,
    string SourceType
);
