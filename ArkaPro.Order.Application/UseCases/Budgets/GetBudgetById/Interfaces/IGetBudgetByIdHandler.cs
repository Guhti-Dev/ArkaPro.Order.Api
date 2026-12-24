using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Interfaces;

public interface IGetBudgetByIdHandler
{
    Task<GetBudgetByIdResult> HandleAsync(GetBudgetByIdQuery query, CancellationToken cancellationToken = default);
}
