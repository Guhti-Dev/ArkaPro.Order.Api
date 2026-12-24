using ArkaPro.Order.Application.UseCases.Categories.GetCategoryById.Contracts;

namespace ArkaPro.Order.Application.UseCases.Categories.GetCategoryById.Interfaces;

public interface IGetCategoryByIdHandler
{
    Task<GetCategoryByIdResult> HandleAsync(GetCategoryByIdQuery query, CancellationToken cancellationToken = default);
}
