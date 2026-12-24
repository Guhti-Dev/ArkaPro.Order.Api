using ArkaPro.Order.Application.UseCases.Budgets.GetBudgets.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetBudgets.Interfaces;

public interface IGetBudgetsHandler
{
    Task<GetBudgetsResult> HandleAsync(GetBudgetsQuery query, CancellationToken cancellationToken = default);
}
