namespace ArkaPro.Order.Application.UseCases.Categories.DeleteCategory.Contracts;

public record DeleteCategoryCommand(Guid Id, Guid BusinessId);
