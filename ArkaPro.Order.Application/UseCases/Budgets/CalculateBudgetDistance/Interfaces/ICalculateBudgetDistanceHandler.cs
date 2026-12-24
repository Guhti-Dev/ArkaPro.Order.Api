using ArkaPro.Order.Application.UseCases.Budgets.CalculateBudgetDistance.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.CalculateBudgetDistance.Interfaces;

public interface ICalculateBudgetDistanceHandler
{
    Task<CalculateBudgetDistanceResult> HandleAsync(
        CalculateBudgetDistanceCommand command,
        CancellationToken cancellationToken = default);
}
