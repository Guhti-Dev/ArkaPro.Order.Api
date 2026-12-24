using ArkaPro.Order.Domain.Common;
using ArkaPro.Order.Domain.Entity.Category;

namespace ArkaPro.Order.Domain.Interfaces;

public interface ICategoryRepository
{
    Task AddAsync(Category category, CancellationToken cancellationToken = default);
    Task<List<Category>> GetByOperationalUnitAsync(Guid operationalUnitId, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Busca paginada: texto no nome, período pela data de cadastro.</summary>
    Task<PagedList<Category>> SearchAsync(Guid operationalUnitId, Guid businessId, ListFilter filter, CancellationToken cancellationToken = default);
    Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsInOperationalUnitAsync(Guid categoryId, Guid operationalUnitId, CancellationToken cancellationToken = default);
    Task<bool> HasServicesAsync(Guid categoryId, CancellationToken cancellationToken = default);
    Task<Dictionary<Guid, int>> GetServiceCountsAsync(IEnumerable<Guid> categoryIds, CancellationToken cancellationToken = default);
    void Remove(Category category);
}
