using ArkaPro.Order.Domain.Common;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetBudgets.Contracts;

/// <param name="Filter">Busca (número ou cliente), período e paginação. Nulo = lista completa.</param>
/// <param name="Status">Status do orçamento (Draft, Pending, Approved...). Nulo = todos.</param>
public record GetBudgetsQuery(Guid OperationalUnitId, Guid BusinessId, ListFilter? Filter = null, string? Status = null);

/// <param name="TotalCount">Total de orçamentos que atendem ao filtro (todas as páginas).</param>
/// <param name="StatusCounts">Quantidade por status com a mesma busca/período, para os filtros da tela.</param>
public record GetBudgetsResult(
    List<BudgetSummaryDto> Budgets,
    int TotalCount = 0,
    int? Page = null,
    int? PageSize = null,
    Dictionary<string, int>? StatusCounts = null);

public record BudgetSummaryDto(
    Guid Id,
    Guid PublicId,
    string Number,
    string Status,
    DateTime IssueDate,
    DateTime ValidUntil,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal Total,
    decimal? TotalMaterialCost,
    bool MaterialCostPassedThrough,
    decimal Profit,
    bool ShowAdditionalAmount,
    bool ShowMaterialValues,
    string? Description,
    Guid ClientId,
    string ClientName,
    DateTime CreatedAt,
    /// <summary>Dia em que o orçamento foi aberto (data de calendário): base do filtro de período.</summary>
    DateTime OpenedAt
);
