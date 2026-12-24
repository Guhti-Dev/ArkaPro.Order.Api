using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Domain.Common;
using Microsoft.EntityFrameworkCore;
using ArkaPro.Order.Domain.Entity.Category;
using ArkaPro.Order.Domain.Interfaces;
using ArkaPro.Order.Infrastructure.Persistence;

namespace ArkaPro.Order.Infrastructure.Repositories;

public class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _context;
    private readonly IBusinessDirectory _units;

    public CategoryRepository(AppDbContext context, IBusinessDirectory units)
    {
        _context = context;
        _units   = units;
    }

    public async Task AddAsync(Category category, CancellationToken cancellationToken = default)
        => await _context.Categories.AddAsync(category, cancellationToken);

    public async Task<List<Category>> GetByOperationalUnitAsync(
        Guid operationalUnitId,
        Guid businessId,
        CancellationToken cancellationToken = default)
    {
        // Unidade de outra empresa → lista vazia (a unidade vive no Business; resposta em cache)
        if (!await _units.OperationalUnitBelongsToBusinessAsync(operationalUnitId, businessId, cancellationToken))
            return [];

        return await _context.Categories
            .Where(c => c.OperationalUnitId == operationalUnitId
                     && c.Status == CategoryStatus.Active)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedList<Category>> SearchAsync(
        Guid operationalUnitId, Guid businessId, ListFilter filter, CancellationToken cancellationToken = default)
    {
        // Unidade de outra empresa → lista vazia (a unidade vive no Business; resposta em cache)
        if (!await _units.OperationalUnitBelongsToBusinessAsync(operationalUnitId, businessId, cancellationToken))
            return new PagedList<Category>([], 0);

        var query = _context.Categories
            .Where(c => c.OperationalUnitId == operationalUnitId
                     && c.Status == CategoryStatus.Active);

        if (filter.From is { } from) query = query.Where(c => c.CreatedAt >= from);
        if (filter.To is { } to)     query = query.Where(c => c.CreatedAt < to);
        if (filter.HasSearch)
        {
            var pattern = filter.SearchPattern;
            query = query.Where(c => EF.Functions.ILike(c.Name, pattern, ListFilter.LikeEscape));
        }

        return await query
            .OrderBy(c => c.Name)
            .ThenBy(c => c.Id)
            .ToPagedListAsync(filter, cancellationToken);
    }

    public async Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Categories
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<bool> ExistsInOperationalUnitAsync(
        Guid categoryId,
        Guid operationalUnitId,
        CancellationToken cancellationToken = default)
    {
        return await _context.Categories
            .AnyAsync(c => c.Id == categoryId && c.OperationalUnitId == operationalUnitId, cancellationToken);
    }

    public async Task<bool> HasServicesAsync(Guid categoryId, CancellationToken cancellationToken = default)
        => await _context.Services.AnyAsync(s => s.CategoryId == categoryId, cancellationToken);

    public async Task<Dictionary<Guid, int>> GetServiceCountsAsync(
        IEnumerable<Guid> categoryIds,
        CancellationToken cancellationToken = default)
    {
        var idList = categoryIds.ToList();
        if (idList.Count == 0) return new Dictionary<Guid, int>();

        return await _context.Services
            .Where(s => s.CategoryId != null && idList.Contains(s.CategoryId!.Value))
            .GroupBy(s => s.CategoryId!.Value)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, cancellationToken);
    }

    public void Remove(Category category) => _context.Categories.Remove(category);
}
