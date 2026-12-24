using ArkaPro.Order.Application.UseCases.BudgetConfig.UpsertBudgetSettings.Contracts;

namespace ArkaPro.Order.Application.UseCases.BudgetConfig.UpsertBudgetSettings.Interfaces;

public interface IUpsertBudgetSettingsHandler
{
    Task HandleAsync(UpsertBudgetSettingsCommand command, CancellationToken cancellationToken = default);
}
