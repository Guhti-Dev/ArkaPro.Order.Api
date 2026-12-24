using ArkaPro.Order.Application.UseCases.Budgets.ResendBudgetSecureCode.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.ResendBudgetSecureCode.Interfaces;

public interface IResendBudgetSecureCodeHandler
{
    Task<ResendBudgetSecureCodeResult> HandleAsync(
        ResendBudgetSecureCodeCommand command,
        CancellationToken cancellationToken = default);
}
