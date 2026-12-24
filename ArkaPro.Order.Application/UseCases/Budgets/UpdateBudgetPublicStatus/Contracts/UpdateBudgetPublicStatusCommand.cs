using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetPublicStatus.Contracts;

public record UpdateBudgetPublicStatusCommand(
    Guid PublicId,
    BudgetStatus NewStatus,
    string? SecureCode
);

public record UpdateBudgetPublicStatusBody(
    string Status,
    string? SecureCode
);
