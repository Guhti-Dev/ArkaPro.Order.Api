using ArkaPro.Order.Domain.Common;
using ArkaPro.Order.Domain.Entity.Service;

namespace ArkaPro.Order.Application.UseCases.Services.GetServices.Contracts;

/// <param name="Filter">Busca (serviço ou categoria), período de cadastro e paginação. Nulo = lista completa.</param>
public record GetServicesQuery(Guid OperationalUnitId, Guid BusinessId, ListFilter? Filter = null);

public record GetServicesResult(
    List<GetServiceDto> Services,
    int TotalCount = 0,
    int? Page = null,
    int? PageSize = null);

public record GetServiceDto(
    Guid Id,
    string Name,
    string? Description,
    string? CategoryName,
    string? CategoryColor,
    string? CategoryStatus,
    string? UnitOfMeasureSymbol,
    decimal Price,
    int? EstimatedDuration,
    ServiceStatus Status,
    /// <summary>URL da imagem do serviço, ou null quando não há imagem.</summary>
    string? ImageUrl = null
);
