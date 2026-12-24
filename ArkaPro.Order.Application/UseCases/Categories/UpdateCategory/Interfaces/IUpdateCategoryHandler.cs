using ArkaPro.Order.Application.UseCases.Categories.UpdateCategory.Contracts;

namespace ArkaPro.Order.Application.UseCases.Categories.UpdateCategory.Interfaces;

public interface IUpdateCategoryHandler
{
    Task HandleAsync(UpdateCategoryCommand command, CancellationToken cancellationToken = default);
}
