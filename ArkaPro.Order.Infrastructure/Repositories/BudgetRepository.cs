using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Domain.Common;
using Microsoft.EntityFrameworkCore;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Interfaces;
using ArkaPro.Order.Infrastructure.Persistence;

namespace ArkaPro.Order.Infrastructure.Repositories;

public class BudgetRepository : IBudgetRepository
{
    private readonly AppDbContext _context;
    private readonly IBusinessDirectory _units;
    private readonly IClientDirectory _clients;

    public BudgetRepository(AppDbContext context, IBusinessDirectory units, IClientDirectory clients)
    {
        _context = context;
        _units   = units;
        _clients = clients;
    }

    public async Task AddAsync(Budget budget, CancellationToken cancellationToken = default)
        => await _context.Budgets.AddAsync(budget, cancellationToken);

    public async Task<int> CountByOperationalUnitAsync(
        Guid operationalUnitId,
        CancellationToken cancellationToken = default)
        => await _context.Budgets
            .Where(b => b.OperationalUnitId == operationalUnitId)
            .Select(b => b.PublicId)
            .Distinct()
            .CountAsync(cancellationToken);

    public async Task<List<Budget>> GetByOperationalUnitAsync(
        Guid operationalUnitId,
        CancellationToken cancellationToken = default)
        => await _context.Budgets
            .Where(b => b.OperationalUnitId == operationalUnitId && b.Status != BudgetStatus.Superseded && b.Status != BudgetStatus.Deleted)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Orçamentos ativos da unidade com busca (número ou cliente) e período aplicados. O período é
    /// pela data de ABERTURA (dia em Brasília), a mesma do dashboard: editar não muda o mês do orçamento.
    /// </summary>
    private async Task<IQueryable<Budget>> FilteredBudgetsAsync(Guid operationalUnitId, ListFilter filter, CancellationToken ct)
    {
        var query = _context.Budgets
            .Where(b => b.OperationalUnitId == operationalUnitId
                        && b.Status != BudgetStatus.Superseded
                        && b.Status != BudgetStatus.Deleted);

        if (filter.From is { } from)
        {
            var fromDay = CalendarDate.DayInBrazil(from);
            query = query.Where(b => b.OpenedAt >= fromDay);
        }
        if (filter.To is { } to)   // exclusivo: meia-noite do dia seguinte ao fim do período
        {
            var toDay = CalendarDate.DayInBrazil(to);
            query = query.Where(b => b.OpenedAt < toDay);
        }

        if (filter.HasSearch)
        {
            var pattern = filter.SearchPattern;
            // Nome do cliente vive no Customer: ele devolve os ids dos clientes da empresa que batem
            var businessId = await _units.GetBusinessIdByOperationalUnitAsync(operationalUnitId, ct);
            var clientIds = businessId is { } b0
                ? await _clients.SearchIdsAsync(b0, filter.Search!, ct)
                : [];
            query = query.Where(b =>
                EF.Functions.ILike(b.Number, pattern, ListFilter.LikeEscape)
                || clientIds.Contains(b.ClientId));
        }

        return query;
    }

    public async Task<PagedList<Budget>> SearchAsync(
        Guid operationalUnitId, ListFilter filter, BudgetStatus? status, CancellationToken cancellationToken = default)
    {
        var query = await FilteredBudgetsAsync(operationalUnitId, filter, cancellationToken);
        if (status is { } st) query = query.Where(b => b.Status == st);
        return await query.OrderByDescending(b => b.CreatedAt).ToPagedListAsync(filter, cancellationToken);
    }

    public async Task<Dictionary<BudgetStatus, int>> CountByStatusAsync(
        Guid operationalUnitId, ListFilter filter, CancellationToken cancellationToken = default)
        => await (await FilteredBudgetsAsync(operationalUnitId, filter, cancellationToken))
            .GroupBy(b => b.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

    public async Task<Budget?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Budgets
            .Include(b => b.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.Id))
                .ThenInclude(i => i.Materials)
            .Include(b => b.ServiceAddresses)
                .ThenInclude(ba => ba.Address)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<BudgetAccessInfo?> GetAccessInfoAsync(Guid id, bool byPublicId, CancellationToken cancellationToken = default)
    {
        var budgets = _context.Budgets.AsNoTracking();
        budgets = byPublicId
            ? budgets.Where(b => b.PublicId == id && b.Status != BudgetStatus.Superseded && b.Status != BudgetStatus.Deleted)
            : budgets.Where(b => b.Id == id);

        var row = await budgets
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new { b.Id, b.OperationalUnitId, b.EnableLinkApproval, b.SecureCode })
            .FirstOrDefaultAsync(cancellationToken);
        if (row is null) return null;

        // Empresa da unidade vem do Business (em cache); unidade que não existe mais = sem acesso
        var businessId = await _units.GetBusinessIdByOperationalUnitAsync(row.OperationalUnitId, cancellationToken);
        return businessId is { } b ? new BudgetAccessInfo(row.Id, b, row.EnableLinkApproval, row.SecureCode) : null;
    }

    public async Task<Budget?> GetActiveByPublicIdAsync(Guid publicId, CancellationToken cancellationToken = default)
        => await _context.Budgets
            .Include(b => b.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.Id))
                .ThenInclude(i => i.Materials)
            .Include(b => b.ServiceAddresses)
                .ThenInclude(ba => ba.Address)
            .Where(b => b.PublicId == publicId && b.Status != BudgetStatus.Superseded && b.Status != BudgetStatus.Deleted)
            .OrderByDescending(b => b.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);


    /// <summary>Versões em vigor da unidade (sem as substituídas por edição e sem excluídos).</summary>
    private IQueryable<Budget> Current(Guid operationalUnitId)
        => _context.Budgets.AsNoTracking().Where(b => b.OperationalUnitId == operationalUnitId
            && b.Status != BudgetStatus.Superseded && b.Status != BudgetStatus.Deleted);

    public Task<int> CountOpenedAsync(Guid operationalUnitId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
        => Current(operationalUnitId).CountAsync(b => b.OpenedAt >= from && b.OpenedAt <= to, cancellationToken);

    public async Task<(decimal Value, int Count)> GetInNegotiationAsync(
        Guid operationalUnitId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var result = await Current(operationalUnitId)
            .Where(b => (b.Status == BudgetStatus.Draft || b.Status == BudgetStatus.Pending)
                && b.OpenedAt >= from && b.OpenedAt <= to)
            .GroupBy(_ => 1)
            .Select(g => new { Value = g.Sum(b => b.Total), Count = g.Count() })
            .FirstOrDefaultAsync(cancellationToken);
        return result is null ? (0m, 0) : (result.Value, result.Count);
    }

    public async Task<(decimal Profit, int Count)> GetApprovedVolumeProfitAsync(
        Guid operationalUnitId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var result = await Current(operationalUnitId)
            .Where(b => b.Status == BudgetStatus.Approved && b.DecisionDate >= from && b.DecisionDate <= to)
            .GroupBy(_ => 1)
            .Select(g => new { Profit = g.Sum(b => b.Profit), Count = g.Count() })
            .FirstOrDefaultAsync(cancellationToken);
        return result is null ? (0m, 0) : (result.Profit, result.Count);
    }

    public async Task<List<BudgetDayEvents>> GetDailyEventsAsync(
        Guid operationalUnitId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var opened = await Current(operationalUnitId)
            .Where(b => b.OpenedAt >= from && b.OpenedAt <= to)
            .GroupBy(b => b.OpenedAt)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var decided = await Current(operationalUnitId)
            .Where(b => (b.Status == BudgetStatus.Approved || b.Status == BudgetStatus.Rejected)
                && b.DecisionDate >= from && b.DecisionDate <= to)
            .GroupBy(b => new { Date = b.DecisionDate!.Value, b.Status })
            .Select(g => new { g.Key.Date, g.Key.Status, Count = g.Count() })
            .ToListAsync(cancellationToken);

        // Datas de calendário (meia-noite UTC do dia): o dia é a própria data
        var days = new List<BudgetDayEvents>();
        for (var d = from.Date; d <= to.Date; d = d.AddDays(1))
        {
            var day = DateTime.SpecifyKind(d, DateTimeKind.Utc);
            days.Add(new BudgetDayEvents(
                day,
                opened.Where(x => x.Date.Date == d).Sum(x => x.Count),
                decided.Where(x => x.Date.Date == d && x.Status == BudgetStatus.Approved).Sum(x => x.Count),
                decided.Where(x => x.Date.Date == d && x.Status == BudgetStatus.Rejected).Sum(x => x.Count)));
        }
        return days;
    }

    public Task<List<Budget>> GetRecentInPeriodAsync(
        Guid operationalUnitId, DateTime from, DateTime to, int count, CancellationToken cancellationToken = default)
        => Current(operationalUnitId)
            .Where(b => (b.OpenedAt >= from && b.OpenedAt <= to)
                || (b.Status == BudgetStatus.Approved && b.DecisionDate >= from && b.DecisionDate <= to))
            // Último evento primeiro: aprovado hoje (aberto em outro mês) vem no topo
            .OrderByDescending(b => b.DecisionDate != null && b.DecisionDate > b.OpenedAt ? b.DecisionDate.Value : b.OpenedAt)
            .ThenByDescending(b => b.UpdatedAt ?? b.CreatedAt)
            .ThenByDescending(b => b.Number)
            .Take(count)
            .ToListAsync(cancellationToken);

    public async Task<List<(DateTime Date, int Count)>> GetBudgetsByCreationDateAsync(
        Guid operationalUnitId,
        CancellationToken cancellationToken = default)
    {
        var dates = await _context.Budgets
            .Where(b => b.OperationalUnitId == operationalUnitId && b.Status != BudgetStatus.Superseded && b.Status != BudgetStatus.Deleted)
            .Select(b => b.CreatedAt.Date)
            .ToListAsync(cancellationToken);

        return dates
            .GroupBy(d => d)
            .OrderBy(g => g.Key)
            .Select(g => (Date: g.Key, Count: g.Count()))
            .ToList();
    }

    public async Task<List<(string ServiceName, int Count)>> GetTopServicesAsync(
        Guid operationalUnitId,
        int take,
        CancellationToken cancellationToken = default)
    {
        var services = await _context.Budgets
            .Where(b => b.OperationalUnitId == operationalUnitId && b.Status != BudgetStatus.Superseded && b.Status != BudgetStatus.Deleted)
            .SelectMany(b => b.Items)
            .Select(i => i.ServiceNameSnapshot)
            .ToListAsync(cancellationToken);

        return services
            .GroupBy(name => name)
            .OrderByDescending(g => g.Count())
            .Take(take)
            .Select(g => (ServiceName: g.Key, Count: g.Count()))
            .ToList();
    }

    public async Task<List<(int Year, int Month, decimal Total)>> GetApprovedVolumeByMonthAsync(
        Guid operationalUnitId,
        CancellationToken cancellationToken = default)
    {
        var approvedStatuses = new[] { BudgetStatus.Approved, BudgetStatus.InExecution, BudgetStatus.Completed };

        var budgets = await _context.Budgets
            .Where(b => b.OperationalUnitId == operationalUnitId
                && b.Status != BudgetStatus.Superseded && b.Status != BudgetStatus.Deleted
                && approvedStatuses.Contains(b.Status))
            .Select(b => new { b.CreatedAt, b.Total })
            .ToListAsync(cancellationToken);

        return budgets
            .GroupBy(b => new { b.CreatedAt.Year, b.CreatedAt.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .Select(g => (Year: g.Key.Year, Month: g.Key.Month, Total: g.Sum(b => b.Total)))
            .ToList();
    }

    public async Task<List<(string Status, int Count)>> GetStatusDistributionAsync(
        Guid operationalUnitId,
        CancellationToken cancellationToken = default)
    {
        var statuses = await _context.Budgets
            .Where(b => b.OperationalUnitId == operationalUnitId && b.Status != BudgetStatus.Superseded && b.Status != BudgetStatus.Deleted)
            .Select(b => b.Status)
            .ToListAsync(cancellationToken);

        return statuses
            .GroupBy(s => s)
            .Select(g => (Status: g.Key.ToString(), Count: g.Count()))
            .ToList();
    }
}
