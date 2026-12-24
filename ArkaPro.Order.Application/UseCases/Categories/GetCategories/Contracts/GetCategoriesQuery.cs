using ArkaPro.Order.Domain.Common;

namespace ArkaPro.Order.Application.UseCases.Categories.GetCategories.Contracts;

/// <param name="Filter">Busca por nome, período de cadastro e paginação. Nulo = lista completa.</param>
public record GetCategoriesQuery(Guid OperationalUnitId, Guid BusinessId, ListFilter? Filter = null);

public record GetCategoriesResult(
    List<GetCategoryDto> Categories,
    int TotalCount = 0,
    int? Page = null,
    int? PageSize = null);

public record GetCategoryDto(Guid Id, string Name, string? Description, string? Color, int ServiceCount, string Status);
