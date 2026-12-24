using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.UseCases.Categories.GetCategories.Contracts;
using ArkaPro.Order.Application.UseCases.Categories.GetCategories.Interfaces;
using ArkaPro.Order.Domain.Common;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Categories.GetCategories.Handlers;

public class GetCategoriesHandler : IGetCategoriesHandler
{
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly ICategoryRepository _categoryRepository;

    public GetCategoriesHandler(ICategoryRepository categoryRepository, ICacheService cache, CacheKeys keys)
        {
        _categoryRepository = categoryRepository;
        _cache = cache;
        _keys  = keys;
    }

    public async Task<GetCategoriesResult> HandleAsync(GetCategoriesQuery query, CancellationToken cancellationToken = default)
    {
        var key = await _keys.ForBusinessAsync(query.BusinessId, "categories", new { query.OperationalUnitId, query.Filter }, cancellationToken, CacheArea.Catalog);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.Reference, cancellationToken);
    }

    private async Task<GetCategoriesResult> LoadAsync(GetCategoriesQuery query, CancellationToken cancellationToken = default)
    {
        var filter = query.Filter ?? ListFilter.None;
        var page = await _categoryRepository.SearchAsync(
            query.OperationalUnitId, query.BusinessId, filter, cancellationToken);
        var categories = page.Items;

        var serviceCounts = await _categoryRepository.GetServiceCountsAsync(
            categories.Select(c => c.Id), cancellationToken);

        return new GetCategoriesResult(
            categories.Select(c => new GetCategoryDto(
                c.Id, c.Name, c.Description, c.Color,
                serviceCounts.GetValueOrDefault(c.Id, 0),
                c.Status.ToString())).ToList(),
            page.TotalCount,
            filter.IsPaged ? filter.SafePage : null,
            filter.IsPaged ? filter.SafePageSize : null);
    }
}
