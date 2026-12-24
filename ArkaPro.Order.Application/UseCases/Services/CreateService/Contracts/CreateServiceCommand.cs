namespace ArkaPro.Order.Application.UseCases.Services.CreateService.Contracts;

public record CreateServiceCommand(
    Guid OperationalUnitId,
    Guid BusinessId,
    Guid? CategoryId,
    CreateServiceInlineCategoryDto? NewCategory,
    Guid UnitOfMeasureId,
    string Name,
    string? Description,
    decimal Price,
    int? EstimatedDuration
);

public record CreateServiceInlineCategoryDto(string Name, string? Description, string? Color);

public record CreateServiceBody(
    Guid? CategoryId,
    CreateServiceInlineCategoryDto? NewCategory,
    Guid UnitOfMeasureId,
    string Name,
    string? Description,
    decimal Price,
    int? EstimatedDuration
);

public record CreateServiceResult(Guid Id, string Name, decimal Price, Guid? CategoryId);
