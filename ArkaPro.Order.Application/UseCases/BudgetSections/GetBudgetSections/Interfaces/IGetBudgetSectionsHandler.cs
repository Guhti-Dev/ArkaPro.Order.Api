using ArkaPro.Order.Application.UseCases.BudgetSections.GetBudgetSections.Contracts;

namespace ArkaPro.Order.Application.UseCases.BudgetSections.GetBudgetSections.Interfaces;

public interface IGetBudgetSectionsHandler
{
    Task<GetBudgetSectionsResult> HandleAsync(GetBudgetSectionsQuery query, CancellationToken cancellationToken = default);
}
