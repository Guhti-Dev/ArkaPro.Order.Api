using ArkaPro.Order.Application.UseCases.BudgetConfig.GetBudgetSettings.Contracts;

namespace ArkaPro.Order.Application.UseCases.BudgetConfig.GetBudgetSettings.Interfaces;

public interface IGetBudgetSettingsHandler
{
    Task<GetBudgetSettingsResult> HandleAsync(GetBudgetSettingsQuery query, CancellationToken cancellationToken = default);
}
