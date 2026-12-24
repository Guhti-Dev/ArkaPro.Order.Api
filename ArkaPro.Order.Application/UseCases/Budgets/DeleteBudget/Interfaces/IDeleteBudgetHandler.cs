using ArkaPro.Order.Application.UseCases.Budgets.DeleteBudget.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.DeleteBudget.Interfaces;

public interface IDeleteBudgetHandler
{
    Task HandleAsync(DeleteBudgetCommand command, CancellationToken cancellationToken = default);
}
