using Microsoft.EntityFrameworkCore;
using ArkaPro.Order.Domain.Common;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Interfaces;
using ArkaPro.Order.Infrastructure.Persistence;

namespace ArkaPro.Order.Infrastructure.Repositories;

public class BudgetSectionRepository : IBudgetSectionRepository
{
    private readonly AppDbContext _context;

    public BudgetSectionRepository(AppDbContext context) => _context = context;

    public Task<PagedList<BudgetSection>> SearchAsync(
        Guid businessId, ListFilter filter, CancellationToken cancellationToken = default)
    {
        // "Geral" não é uma divisão que o usuário escolhe ou edita
        var query = _context.BudgetSections.Where(s => s.BusinessId == businessId && !s.IsGeneral);

        if (filter.From is { } from) query = query.Where(s => s.CreatedAt >= from);
        if (filter.To is { } to)     query = query.Where(s => s.CreatedAt < to);
        if (filter.HasSearch)
        {
            // Pelo nome normalizado: "banheiro" encontra "Banheiro", "cozinha" encontra "Cozinha gourmét"
            var pattern = (filter with { Search = BudgetSection.Normalize(filter.Search) }).SearchPattern;
            query = query.Where(s => EF.Functions.ILike(s.SearchKey, pattern, ListFilter.LikeEscape));
        }

        return query
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .ToPagedListAsync(filter, cancellationToken);
    }

    public async Task<BudgetSection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.BudgetSections.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<List<BudgetSection>> GetBySearchKeysAsync(
        Guid businessId, IEnumerable<string> searchKeys, CancellationToken cancellationToken = default)
    {
        var keys = searchKeys.Distinct().ToList();
        if (keys.Count == 0) return new();
        return await _context.BudgetSections
            .Where(s => s.BusinessId == businessId && keys.Contains(s.SearchKey))
            .ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<Guid, int>> GetUsageCountsAsync(
        IEnumerable<Guid> sectionIds, CancellationToken cancellationToken = default)
    {
        var ids = sectionIds.Distinct().ToList();
        if (ids.Count == 0) return new();

        return await _context.BudgetItems
            .Where(i => i.SectionId != null && ids.Contains(i.SectionId.Value))
            .Join(_context.Budgets.Where(b => b.Status != BudgetStatus.Superseded && b.Status != BudgetStatus.Deleted),
                  i => i.BudgetId, b => b.Id, (i, b) => new { SectionId = i.SectionId!.Value, BudgetId = b.Id })
            .Distinct()
            .GroupBy(x => x.SectionId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);
    }

    public async Task<BudgetSection> GetOrCreateGeneralAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        var local = _context.BudgetSections.Local.FirstOrDefault(s => s.BusinessId == businessId && s.IsGeneral);
        if (local is not null) return local;
        var general = await _context.BudgetSections.FirstOrDefaultAsync(s => s.BusinessId == businessId && s.IsGeneral, cancellationToken);
        if (general is not null) return general;
        general = BudgetSection.CreateGeneral(businessId);
        await _context.BudgetSections.AddAsync(general, cancellationToken);
        return general;
    }

    public async Task AddAsync(BudgetSection section, CancellationToken cancellationToken = default)
        => await _context.BudgetSections.AddAsync(section, cancellationToken);

    public void Remove(BudgetSection section) => _context.BudgetSections.Remove(section);
}
