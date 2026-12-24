using ArkaPro.Order.Domain.Entity.UnitOfMeasure;

namespace ArkaPro.Order.Domain.Interfaces;

public interface IUnitOfMeasureRepository
{
    Task<List<UnitOfMeasure>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
}
