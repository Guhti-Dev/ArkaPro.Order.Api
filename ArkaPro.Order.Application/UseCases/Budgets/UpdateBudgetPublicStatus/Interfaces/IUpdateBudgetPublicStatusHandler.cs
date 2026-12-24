using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetPublicStatus.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetPublicStatus.Interfaces;

public interface IUpdateBudgetPublicStatusHandler
{
    Task HandleAsync(UpdateBudgetPublicStatusCommand command, CancellationToken cancellationToken = default);
}
