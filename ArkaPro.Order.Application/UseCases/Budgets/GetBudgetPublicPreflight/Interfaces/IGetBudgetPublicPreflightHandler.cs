using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetPublicPreflight.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetBudgetPublicPreflight.Interfaces;

public interface IGetBudgetPublicPreflightHandler
{
    Task<GetBudgetPublicPreflightResult> HandleAsync(GetBudgetPublicPreflightQuery query, CancellationToken cancellationToken = default);
}
