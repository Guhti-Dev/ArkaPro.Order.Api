namespace ArkaPro.Order.Application.UseCases.Categories.GetCategoryById.Contracts;

public record GetCategoryByIdQuery(Guid Id, Guid BusinessId);

public record GetCategoryByIdResult(Guid Id, string Name, string? Description, string? Color, string Status, DateTime CreatedAt, DateTime? UpdatedAt);
