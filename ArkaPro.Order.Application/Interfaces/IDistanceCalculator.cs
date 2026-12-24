namespace ArkaPro.Order.Application.Interfaces;

/// <summary>
/// Calcula a distância rodoviária entre dois endereços (origin → destination).
/// Implementação atual usa Google Distance Matrix. A interface vive na camada
/// Application pra que os handlers não dependam de SDK específico — facilita
/// trocar provider (Bing, HERE, OpenRouteService) sem mexer em use cases.
/// </summary>
public interface IDistanceCalculator
{
    Task<DistanceResult?> CalculateAsync(string originAddress, string destinationAddress, CancellationToken cancellationToken = default);
}

/// <summary>
/// Resultado bruto do cálculo. <see cref="DistanceKm"/> é arredondado a 2
/// casas; <see cref="DurationMinutes"/> é tempo estimado em condições normais
/// (sem trânsito ao vivo — Distance Matrix usa modelo "best_guess" só com
/// `departure_time`, que não passamos hoje).
/// </summary>
public record DistanceResult(decimal DistanceKm, int? DurationMinutes);
