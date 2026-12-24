using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Interfaces;

public interface ICreateBudgetHandler
{
    Task<CreateBudgetResult> HandleAsync(CreateBudgetCommand command, CancellationToken cancellationToken = default);
}
