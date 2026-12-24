using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.CalculateBudgetDistance.Contracts;

/// <summary>
/// Comando de cálculo de distância invocado pelo front enquanto edita o
/// orçamento. Mesma regra do save: quando <see cref="ServiceAtClientAddress"/>
/// é true, o handler usa o endereço principal do cliente; senão, usa
/// <see cref="ServiceAddress"/>. Endereço da origem (empresa) é resolvido
/// pelo handler via BusinessProfile da OU autenticada.
/// </summary>
public record CalculateBudgetDistanceCommand(
    Guid OperationalUnitId,
    Guid BusinessId,
    Guid ClientId,
    bool ServiceAtClientAddress,
    BudgetServiceAddressDto? ServiceAddress);

public record CalculateBudgetDistanceBody(
    Guid ClientId,
    bool ServiceAtClientAddress,
    BudgetServiceAddressDto? ServiceAddress);

/// <summary>
/// <see cref="DistanceKm"/> é null quando não foi possível calcular (endereço
/// ausente, sem rota, API falhou). UI deve mostrar mensagem genérica em vez
/// de propagar erro.
/// </summary>
public record CalculateBudgetDistanceResult(
    decimal? DistanceKm,
    int? DurationMinutes,
    string? Reason);
