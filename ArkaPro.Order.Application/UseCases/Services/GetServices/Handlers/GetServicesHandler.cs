using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.GetServices.Contracts;
using ArkaPro.Order.Application.UseCases.Services.GetServices.Interfaces;
using ArkaPro.Order.Domain.Common;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Services.GetServices.Handlers;

public class GetServicesHandler : IGetServicesHandler
{
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly IServiceRepository _serviceRepository;
    private readonly IStorageService _storage;

    public GetServicesHandler(IServiceRepository serviceRepository, IStorageService storage, ICacheService cache, CacheKeys keys)
    {
        _serviceRepository = serviceRepository;
        _storage           = storage;
        _cache = cache;
        _keys  = keys;
    }

    public async Task<GetServicesResult> HandleAsync(GetServicesQuery query, CancellationToken cancellationToken = default)
    {
        var key = await _keys.ForBusinessAsync(query.BusinessId, "services", new { query.OperationalUnitId, query.Filter }, cancellationToken, CacheArea.Catalog);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.Reference, cancellationToken);
    }

    private async Task<GetServicesResult> LoadAsync(GetServicesQuery query, CancellationToken cancellationToken = default)
    {
        var filter = query.Filter ?? ListFilter.None;
        var page = await _serviceRepository.SearchAsync(
            query.OperationalUnitId, query.BusinessId, filter, cancellationToken);

        return new GetServicesResult(page.Items.Select(s => new GetServiceDto(
            s.Id,
            s.Name,
            s.Description,
            s.Category?.Name,
            s.Category?.Color,
            s.Category?.Status.ToString(),
            s.UnitOfMeasure?.Symbol,
            s.Price,
            s.EstimatedDuration,
            s.Status,
            string.IsNullOrWhiteSpace(s.ImageUrl) ? null : _storage.GetUrl(s.ImageUrl))).ToList(),
            page.TotalCount,
            filter.IsPaged ? filter.SafePage : null,
            filter.IsPaged ? filter.SafePageSize : null);
    }
}
