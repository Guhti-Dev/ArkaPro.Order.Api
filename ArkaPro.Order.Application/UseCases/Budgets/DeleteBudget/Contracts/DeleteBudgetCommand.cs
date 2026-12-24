namespace ArkaPro.Order.Application.UseCases.Budgets.DeleteBudget.Contracts;

public record DeleteBudgetCommand(Guid Id, Guid BusinessId);
