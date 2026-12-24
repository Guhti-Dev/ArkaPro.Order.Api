using ArkaPro.Order.Application.UseCases.Categories.CreateCategory.Contracts;

namespace ArkaPro.Order.Application.UseCases.Categories.CreateCategory.Interfaces;

public interface ICreateCategoryHandler
{
    Task<CreateCategoryResult> HandleAsync(CreateCategoryCommand command, CancellationToken cancellationToken = default);
}
