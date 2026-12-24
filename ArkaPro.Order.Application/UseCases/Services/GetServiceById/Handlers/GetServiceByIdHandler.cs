using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.GetServiceById.Contracts;
using ArkaPro.Order.Application.UseCases.Services.GetServiceById.Interfaces;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Services.GetServiceById.Handlers;

public class GetServiceByIdHandler : IGetServiceByIdHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly IServiceRepository _serviceRepository;
    private readonly IStorageService _storage;

    public GetServiceByIdHandler(IBusinessDirectory units, IServiceRepository serviceRepository, IStorageService storage, ICacheService cache, CacheKeys keys)
    {
        _units = units;
        _serviceRepository = serviceRepository;
        _storage           = storage;
        _cache = cache;
        _keys  = keys;
    }

    public async Task<GetServiceByIdResult> HandleAsync(GetServiceByIdQuery query, CancellationToken cancellationToken = default)
    {
        var key = await _keys.ForBusinessAsync(query.BusinessId, "service", new { query.Id }, cancellationToken, CacheArea.Catalog);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.Reference, cancellationToken);
    }

    private async Task<GetServiceByIdResult> LoadAsync(GetServiceByIdQuery query, CancellationToken cancellationToken = default)
    {
        var service = await _serviceRepository.GetByIdAsync(query.Id, cancellationToken);

        if (service is null || !await _units.OperationalUnitBelongsToBusinessAsync(service.OperationalUnitId, query.BusinessId, cancellationToken))
            throw new NotFoundException("Serviço não encontrado.");

        return new GetServiceByIdResult(
            service.Id,
            service.Name,
            service.Description,
            service.CategoryId,
            service.Category?.Name,
            service.Category?.Color,
            service.UnitOfMeasureId,
            service.UnitOfMeasure?.Name,
            service.UnitOfMeasure?.Symbol,
            service.Price,
            service.EstimatedDuration,
            service.Status,
            service.CreatedAt,
            service.UpdatedAt,
            string.IsNullOrWhiteSpace(service.ImageUrl) ? null : _storage.GetUrl(service.ImageUrl));
    }
}
