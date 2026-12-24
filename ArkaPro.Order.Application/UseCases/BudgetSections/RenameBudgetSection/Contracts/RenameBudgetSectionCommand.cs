namespace ArkaPro.Order.Application.UseCases.BudgetSections.RenameBudgetSection.Contracts;

public record RenameBudgetSectionCommand(Guid Id, Guid BusinessId, string Name);

public record RenameBudgetSectionBody(string Name);
