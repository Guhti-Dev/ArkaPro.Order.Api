using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;

namespace ArkaPro.Order.Infrastructure.Maps;

/// <summary>
/// Decorator do cálculo de distância: o mesmo par de endereços não volta ao
/// Google Maps (chamada paga) por 30 dias. Só cacheia sucesso — falha ou
/// "sem rota" é tentada de novo na próxima vez.
/// </summary>
public sealed class CachingDistanceCalculator : IDistanceCalculator
{
    private readonly GoogleDistanceCalculator _inner;
    private readonly ICacheService _cache;

    public CachingDistanceCalculator(GoogleDistanceCalculator inner, ICacheService cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<DistanceResult?> CalculateAsync(string originAddress, string destinationAddress, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _cache.GetOrSetAsync(
                CacheKeys.Distance(originAddress, destinationAddress),
                async ct => await _inner.CalculateAsync(originAddress, destinationAddress, ct) ?? throw new NoRouteException(),
                CacheTtl.Distance,
                cancellationToken);
        }
        catch (NoRouteException)
        {
            return null;   // não cacheado: o cache só guarda o que a factory devolve sem exceção
        }
    }

    private sealed class NoRouteException : Exception;
}
