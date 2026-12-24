using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetStatus.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetStatus.Interfaces;

public interface IUpdateBudgetStatusHandler
{
    Task HandleAsync(UpdateBudgetStatusCommand command, CancellationToken cancellationToken = default);
}
