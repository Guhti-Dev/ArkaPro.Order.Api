using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudget.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.UpdateBudget.Interfaces;

public interface IUpdateBudgetHandler
{
    Task<UpdateBudgetResult> HandleAsync(UpdateBudgetCommand command, CancellationToken cancellationToken = default);
}
