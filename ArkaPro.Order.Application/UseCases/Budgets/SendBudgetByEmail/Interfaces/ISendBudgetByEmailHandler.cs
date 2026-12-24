using ArkaPro.Order.Application.UseCases.Budgets.SendBudgetByEmail.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.SendBudgetByEmail.Interfaces;

public interface ISendBudgetByEmailHandler
{
    Task<SendBudgetByEmailResult> HandleAsync(SendBudgetByEmailCommand command, CancellationToken cancellationToken = default);
}
