using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.UseCases.BudgetSections.GetBudgetSections.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetSections.GetBudgetSections.Interfaces;
using ArkaPro.Order.Domain.Common;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.BudgetSections.GetBudgetSections.Handlers;

public class GetBudgetSectionsHandler : IGetBudgetSectionsHandler
{
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly IBudgetSectionRepository _repo;

    public GetBudgetSectionsHandler(IBudgetSectionRepository repo, ICacheService cache, CacheKeys keys) {
        _repo = repo;
        _cache = cache;
        _keys  = keys;
    }

    public async Task<GetBudgetSectionsResult> HandleAsync(
        GetBudgetSectionsQuery query, CancellationToken cancellationToken = default)
    {
        var key = await _keys.ForBusinessAsync(query.BusinessId, "sections", new { query.Filter }, cancellationToken, CacheArea.Sections, CacheArea.Budgets);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.Reference, cancellationToken);
    }

    private async Task<GetBudgetSectionsResult> LoadAsync(
        GetBudgetSectionsQuery query, CancellationToken cancellationToken = default)
    {
        var filter = query.Filter ?? ListFilter.None;
        var page   = await _repo.SearchAsync(query.BusinessId, filter, cancellationToken);
        var usage  = await _repo.GetUsageCountsAsync(page.Items.Select(s => s.Id), cancellationToken);

        return new GetBudgetSectionsResult(
            page.Items.Select(s => new BudgetSectionDto(
                s.Id, s.Name, usage.GetValueOrDefault(s.Id), s.CreatedAt)).ToList(),
            page.TotalCount,
            filter.IsPaged ? filter.SafePage : null,
            filter.IsPaged ? filter.SafePageSize : null);
    }
}
