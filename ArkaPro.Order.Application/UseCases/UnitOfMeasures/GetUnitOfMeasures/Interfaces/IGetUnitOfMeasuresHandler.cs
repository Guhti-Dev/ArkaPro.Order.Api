using ArkaPro.Order.Application.UseCases.UnitOfMeasures.GetUnitOfMeasures.Contracts;

namespace ArkaPro.Order.Application.UseCases.UnitOfMeasures.GetUnitOfMeasures.Interfaces;

public interface IGetUnitOfMeasuresHandler
{
    Task<GetUnitOfMeasuresResult> HandleAsync(CancellationToken cancellationToken = default);
}
