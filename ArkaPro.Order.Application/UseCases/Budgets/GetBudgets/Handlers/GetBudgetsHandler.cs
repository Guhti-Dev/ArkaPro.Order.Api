using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgets.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgets.Interfaces;
using ArkaPro.Order.Domain.Common;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetBudgets.Handlers;

public class GetBudgetsHandler : IGetBudgetsHandler
{
    private readonly IClientDirectory _clients;
    private readonly IBusinessDirectory _units;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly IBudgetRepository _budgetRepository;

    public GetBudgetsHandler(IClientDirectory clients, IBusinessDirectory units, IBudgetRepository budgetRepository, ICacheService cache, CacheKeys keys)
    {
        _clients = clients;
        _units = units;
        _budgetRepository = budgetRepository;
        _cache = cache;
        _keys  = keys;
    }

    public async Task<GetBudgetsResult> HandleAsync(
        GetBudgetsQuery query,
        CancellationToken cancellationToken = default)
    {
        var key = await _keys.ForBusinessAsync(query.BusinessId, "budgets", new { query.OperationalUnitId, query.Filter, query.Status }, cancellationToken, CacheArea.Budgets);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.BudgetList, cancellationToken);
    }

    private async Task<GetBudgetsResult> LoadAsync(
        GetBudgetsQuery query,
        CancellationToken cancellationToken = default)
    {
        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            query.OperationalUnitId, query.BusinessId, cancellationToken);
        if (!ouBelongsToBusiness)
            return new GetBudgetsResult([]);

        var filter = query.Filter ?? ListFilter.None;

        // Status desconhecido ou interno (Superseded/Deleted) é ignorado
        BudgetStatus? status = Enum.TryParse<BudgetStatus>(query.Status, ignoreCase: true, out var parsed)
                               && parsed is not BudgetStatus.Superseded and not BudgetStatus.Deleted
            ? parsed
            : null;

        var page = await _budgetRepository.SearchAsync(query.OperationalUnitId, filter, status, cancellationToken);
        var counts = await _budgetRepository.CountByStatusAsync(query.OperationalUnitId, filter, cancellationToken);
        var budgets = page.Items;

        var clientIds = budgets.Select(b => b.ClientId).Distinct();
        var clientNames = await _clients.GetNamesByIdsAsync(clientIds, cancellationToken);

        var dtos = budgets.Select(b => new BudgetSummaryDto(
            b.Id,
            b.PublicId,
            b.Number,
            b.Status.ToString(),
            b.IssueDate,
            b.ValidUntil,
            b.SubTotal,
            b.DiscountAmount,
            b.Total,
            b.TotalMaterialCost,
            b.MaterialCostPassedThrough,
            b.Profit,
            b.ShowAdditionalAmount,
            b.ShowMaterialValues,
            b.Description,
            b.ClientId,
            clientNames.GetValueOrDefault(b.ClientId, "—"),
            b.CreatedAt,
            b.OpenedAt)).ToList();

        return new GetBudgetsResult(
            dtos,
            page.TotalCount,
            filter.IsPaged ? filter.SafePage : null,
            filter.IsPaged ? filter.SafePageSize : null,
            counts.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value));
    }
}
