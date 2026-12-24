namespace ArkaPro.Order.Application.UseCases.Categories.CreateCategory.Contracts;

public record CreateCategoryCommand(Guid OperationalUnitId, Guid BusinessId, string Name, string? Description, string? Color);

public record CreateCategoryBody(string Name, string? Description, string? Color);

public record CreateCategoryResult(Guid Id, string Name, string? Description, string? Color);
