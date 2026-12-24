namespace ArkaPro.Order.Application.UseCases.UnitOfMeasures.GetUnitOfMeasures.Contracts;

public record GetUnitOfMeasuresResult(List<GetUnitOfMeasureDto> UnitOfMeasures);

public record GetUnitOfMeasureDto(Guid Id, string Name, string Symbol);
