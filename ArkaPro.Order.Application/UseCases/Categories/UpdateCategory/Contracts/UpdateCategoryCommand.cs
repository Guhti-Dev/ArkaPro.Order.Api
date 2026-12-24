namespace ArkaPro.Order.Application.UseCases.Categories.UpdateCategory.Contracts;

public record UpdateCategoryCommand(Guid Id, Guid BusinessId, string Name, string? Description, string? Color, string? Status);

public record UpdateCategoryBody(string Name, string? Description, string? Color, string? Status);
