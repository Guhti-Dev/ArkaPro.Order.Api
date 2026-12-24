using ArkaPro.Order.Domain.Common;
using ArkaPro.Order.Domain.Entity.Service;

namespace ArkaPro.Order.Domain.Interfaces;

public interface IServiceRepository
{
    Task AddAsync(Service service, CancellationToken cancellationToken = default);
    Task<List<Service>> GetByOperationalUnitAsync(Guid operationalUnitId, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Busca paginada: texto no nome do serviço ou da categoria, período pela data de cadastro.</summary>
    Task<PagedList<Service>> SearchAsync(Guid operationalUnitId, Guid businessId, ListFilter filter, CancellationToken cancellationToken = default);
    Task<Service?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Vários serviços numa consulta só (com unidade de medida), por id.</summary>
    Task<Dictionary<Guid, Service>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Key da imagem de cada serviço que tem imagem (inclui serviços desativados).</summary>
    Task<Dictionary<Guid, string>> GetImageKeysAsync(IEnumerable<Guid> serviceIds, CancellationToken cancellationToken = default);
}
