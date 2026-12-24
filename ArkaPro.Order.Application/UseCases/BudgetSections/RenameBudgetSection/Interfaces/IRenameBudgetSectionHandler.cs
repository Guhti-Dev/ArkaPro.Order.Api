using ArkaPro.Order.Application.UseCases.BudgetSections.RenameBudgetSection.Contracts;

namespace ArkaPro.Order.Application.UseCases.BudgetSections.RenameBudgetSection.Interfaces;

public interface IRenameBudgetSectionHandler
{
    Task HandleAsync(RenameBudgetSectionCommand command, CancellationToken cancellationToken = default);
}
