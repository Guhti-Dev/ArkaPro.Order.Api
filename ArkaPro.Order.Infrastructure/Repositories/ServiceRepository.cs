using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Domain.Common;
using Microsoft.EntityFrameworkCore;
using ArkaPro.Order.Domain.Entity.Service;
using ArkaPro.Order.Domain.Interfaces;
using ArkaPro.Order.Infrastructure.Persistence;

namespace ArkaPro.Order.Infrastructure.Repositories;

public class ServiceRepository : IServiceRepository
{
    private readonly AppDbContext _context;
    private readonly IBusinessDirectory _units;

    public ServiceRepository(AppDbContext context, IBusinessDirectory units)
    {
        _context = context;
        _units   = units;
    }

    public async Task AddAsync(Service service, CancellationToken cancellationToken = default)
        => await _context.Services.AddAsync(service, cancellationToken);

    public async Task<List<Service>> GetByOperationalUnitAsync(
        Guid operationalUnitId,
        Guid businessId,
        CancellationToken cancellationToken = default)
    {
        // Unidade de outra empresa → lista vazia (a unidade vive no Business; resposta em cache)
        if (!await _units.OperationalUnitBelongsToBusinessAsync(operationalUnitId, businessId, cancellationToken))
            return [];

        return await _context.Services
            .Include(s => s.Category)
            .Include(s => s.UnitOfMeasure)
            .Where(s => s.OperationalUnitId == operationalUnitId
                        && s.Status == ServiceStatus.Active)
            .OrderBy(s => s.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedList<Service>> SearchAsync(
        Guid operationalUnitId, Guid businessId, ListFilter filter, CancellationToken cancellationToken = default)
    {
        // Unidade de outra empresa → lista vazia (a unidade vive no Business; resposta em cache)
        if (!await _units.OperationalUnitBelongsToBusinessAsync(operationalUnitId, businessId, cancellationToken))
            return new PagedList<Service>([], 0);

        var query = _context.Services
            .Include(s => s.Category)
            .Include(s => s.UnitOfMeasure)
            .Where(s => s.OperationalUnitId == operationalUnitId
                        && s.Status == ServiceStatus.Active);

        if (filter.From is { } from) query = query.Where(s => s.CreatedAt >= from);
        if (filter.To is { } to)     query = query.Where(s => s.CreatedAt < to);

        if (filter.HasSearch)
        {
            var pattern = filter.SearchPattern;
            query = query.Where(s =>
                EF.Functions.ILike(s.Name, pattern, ListFilter.LikeEscape)
                || (s.Category != null && EF.Functions.ILike(s.Category.Name, pattern, ListFilter.LikeEscape)));
        }

        return await query
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .ToPagedListAsync(filter, cancellationToken);
    }

    public async Task<Service?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Services
            .Include(s => s.Category)
            .Include(s => s.UnitOfMeasure)
            .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task<Dictionary<Guid, Service>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0) return new();
        return await _context.Services
            .Include(s => s.UnitOfMeasure)
            .Where(s => list.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, cancellationToken);
    }

    public async Task<Dictionary<Guid, string>> GetImageKeysAsync(
        IEnumerable<Guid> serviceIds, CancellationToken cancellationToken = default)
    {
        var ids = serviceIds.Distinct().ToList();
        if (ids.Count == 0) return new();

        return await _context.Services
            .AsNoTracking()
            .Where(s => ids.Contains(s.Id) && s.ImageUrl != null)
            .ToDictionaryAsync(s => s.Id, s => s.ImageUrl!, cancellationToken);
    }
}
