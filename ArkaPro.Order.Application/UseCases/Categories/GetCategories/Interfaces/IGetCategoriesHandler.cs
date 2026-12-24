using ArkaPro.Order.Application.UseCases.Categories.GetCategories.Contracts;

namespace ArkaPro.Order.Application.UseCases.Categories.GetCategories.Interfaces;

public interface IGetCategoriesHandler
{
    Task<GetCategoriesResult> HandleAsync(GetCategoriesQuery query, CancellationToken cancellationToken = default);
}
