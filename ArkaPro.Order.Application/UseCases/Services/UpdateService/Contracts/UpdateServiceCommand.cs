namespace ArkaPro.Order.Application.UseCases.Services.UpdateService.Contracts;

public record UpdateServiceCommand(
    Guid Id,
    Guid BusinessId,
    Guid? CategoryId,
    Guid UnitOfMeasureId,
    string Name,
    string? Description,
    decimal Price,
    int? EstimatedDuration
);

public record UpdateServiceBody(
    Guid? CategoryId,
    Guid UnitOfMeasureId,
    string Name,
    string? Description,
    decimal Price,
    int? EstimatedDuration
);
