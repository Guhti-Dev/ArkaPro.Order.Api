using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.UseCases.UnitOfMeasures.GetUnitOfMeasures.Contracts;
using ArkaPro.Order.Application.UseCases.UnitOfMeasures.GetUnitOfMeasures.Interfaces;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.UnitOfMeasures.GetUnitOfMeasures.Handlers;

public class GetUnitOfMeasuresHandler : IGetUnitOfMeasuresHandler
{
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly IUnitOfMeasureRepository _repository;

    public GetUnitOfMeasuresHandler(IUnitOfMeasureRepository repository, ICacheService cache, CacheKeys keys)
        {
        _repository = repository;
        _cache = cache;
        _keys  = keys;
    }

    /// <summary>Lista global e estática: 24 h em cache.</summary>
    public Task<GetUnitOfMeasuresResult> HandleAsync(CancellationToken cancellationToken = default)
        => _cache.GetOrSetAsync(CacheKeys.UnitsOfMeasure(), LoadAsync, CacheTtl.Static, cancellationToken);

    private async Task<GetUnitOfMeasuresResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        var units = await _repository.GetAllAsync(cancellationToken);
        return new GetUnitOfMeasuresResult(
            units.Select(u => new GetUnitOfMeasureDto(u.Id, u.Name, u.Symbol)).ToList());
    }
}
