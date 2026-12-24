namespace ArkaPro.Order.Application.UseCases.Budgets.GetBudgetPublicPreflight.Contracts;

public record GetBudgetPublicPreflightQuery(Guid PublicId);

/// <summary>
/// Resposta enxuta consumida pela página pública antes de decidir se mostra
/// o detalhe do orçamento ou pede o código de segurança primeiro. Não expõe
/// nenhum dado financeiro — só identidade mínima e os flags necessários pro
/// fluxo.
/// </summary>
public record GetBudgetPublicPreflightResult(
    bool Found,
    bool RequiresSecureCode,
    string? Status,
    string? Number,
    string? BusinessName,
    string? ClientName
);
