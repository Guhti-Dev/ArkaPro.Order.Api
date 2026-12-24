using ArkaPro.Order.Application.UseCases.BudgetSections.DeleteBudgetSection.Contracts;

namespace ArkaPro.Order.Application.UseCases.BudgetSections.DeleteBudgetSection.Interfaces;

public interface IDeleteBudgetSectionHandler
{
    Task HandleAsync(DeleteBudgetSectionCommand command, CancellationToken cancellationToken = default);
}
