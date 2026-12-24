using ArkaPro.Order.Application.UseCases.Categories.DeleteCategory.Contracts;

namespace ArkaPro.Order.Application.UseCases.Categories.DeleteCategory.Interfaces;

public interface IDeleteCategoryHandler
{
    Task HandleAsync(DeleteCategoryCommand command, CancellationToken cancellationToken = default);
}
