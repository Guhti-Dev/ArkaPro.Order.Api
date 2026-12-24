using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.UseCases.Categories.GetCategoryById.Contracts;
using ArkaPro.Order.Application.UseCases.Categories.GetCategoryById.Interfaces;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Categories.GetCategoryById.Handlers;

public class GetCategoryByIdHandler : IGetCategoryByIdHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly ICategoryRepository _categoryRepository;

    public GetCategoryByIdHandler(IBusinessDirectory units, ICategoryRepository categoryRepository, ICacheService cache, CacheKeys keys)
        {
        _units = units;
        _categoryRepository = categoryRepository;
        _cache = cache;
        _keys  = keys;
    }

    public async Task<GetCategoryByIdResult> HandleAsync(GetCategoryByIdQuery query, CancellationToken cancellationToken = default)
    {
        var key = await _keys.ForBusinessAsync(query.BusinessId, "category", new { query.Id }, cancellationToken, CacheArea.Catalog);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.Reference, cancellationToken);
    }

    private async Task<GetCategoryByIdResult> LoadAsync(GetCategoryByIdQuery query, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(query.Id, cancellationToken);

        if (category is null || !await _units.OperationalUnitBelongsToBusinessAsync(category.OperationalUnitId, query.BusinessId, cancellationToken))
            throw new NotFoundException("Categoria não encontrada.");

        return new GetCategoryByIdResult(category.Id, category.Name, category.Description, category.Color, category.Status.ToString(), category.CreatedAt, category.UpdatedAt);
    }
}
