using ArkaPro.Order.Domain.Entity.Service;

namespace ArkaPro.Order.Application.UseCases.Services.GetServiceById.Contracts;

public record GetServiceByIdQuery(Guid Id, Guid BusinessId);

public record GetServiceByIdResult(
    Guid Id,
    string Name,
    string? Description,
    Guid? CategoryId,
    string? CategoryName,
    string? CategoryColor,
    Guid UnitOfMeasureId,
    string? UnitOfMeasureName,
    string? UnitOfMeasureSymbol,
    decimal Price,
    int? EstimatedDuration,
    ServiceStatus Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    /// <summary>URL da imagem do serviço, ou null quando não há imagem.</summary>
    string? ImageUrl = null
);
