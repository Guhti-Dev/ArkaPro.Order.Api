using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Application.UseCases.Budgets.GetDashboardSummary.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.GetDashboardSummary.Interfaces;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetDashboardSummary.Handlers;

public class GetDashboardSummaryHandler : IGetDashboardSummaryHandler
{
    private readonly IClientDirectory _clients;
    private readonly IBusinessDirectory _units;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly IBudgetRepository _budgetRepository;

    public GetDashboardSummaryHandler(IClientDirectory clients, IBusinessDirectory units, IBudgetRepository budgetRepository, ICacheService cache, CacheKeys keys)
    {
        _clients = clients;
        _units = units;
        _budgetRepository = budgetRepository;
        _cache = cache;
        _keys  = keys;
    }

    public async Task<GetDashboardSummaryResult> HandleAsync(
        GetDashboardSummaryQuery query,
        CancellationToken cancellationToken = default)
    {
        var key = await _keys.ForBusinessAsync(query.BusinessId, "dashboard", new { query.OperationalUnitId, Day = CalendarDate.TodayInBrazil().ToString("yyyy-MM-dd") }, cancellationToken, CacheArea.Budgets);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.BudgetList, cancellationToken);
    }

    private async Task<GetDashboardSummaryResult> LoadAsync(
        GetDashboardSummaryQuery query,
        CancellationToken cancellationToken = default)
    {
        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            query.OperationalUnitId, query.BusinessId, cancellationToken);
        if (!ouBelongsToBusiness)
            return new GetDashboardSummaryResult(0, 0, 0m, 0, 0m, 0, [], []);

        // Mês no horário de Brasília (mesma referência da data de emissão)
        var today = CalendarDate.TodayInBrazil();
        var currentMonthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var currentMonthEnd   = currentMonthStart.AddMonths(1).AddDays(-1);
        var prevMonthStart    = currentMonthStart.AddMonths(-1);
        var prevMonthEnd      = currentMonthStart.AddDays(-1);

        // Cada orçamento pertence ao mês em que foi aberto; aprovação/recusa conta no mês em que aconteceu
        var currentMonthCount = await _budgetRepository.CountOpenedAsync(
            query.OperationalUnitId, currentMonthStart, currentMonthEnd, cancellationToken);

        var previousMonthCount = await _budgetRepository.CountOpenedAsync(
            query.OperationalUnitId, prevMonthStart, prevMonthEnd, cancellationToken);

        var (inNegotiationValue, inNegotiationCount) = await _budgetRepository.GetInNegotiationAsync(
            query.OperationalUnitId, currentMonthStart, currentMonthEnd, cancellationToken);

        var (approvedProfit, approvedCount) = await _budgetRepository.GetApprovedVolumeProfitAsync(
            query.OperationalUnitId, currentMonthStart, currentMonthEnd, cancellationToken);

        // Recentes = os mesmos dos cards (abertos ou aprovados no mês), 5 no máximo
        var recentBudgets = await _budgetRepository.GetRecentInPeriodAsync(
            query.OperationalUnitId, currentMonthStart, currentMonthEnd, 5, cancellationToken);

        var clientIds  = recentBudgets.Select(b => b.ClientId).Distinct();
        var clientNames = await _clients.GetNamesByIdsAsync(clientIds, cancellationToken);

        var recentDtos = recentBudgets.Select(b => new DashboardBudgetDto(
            b.Id,
            b.Number,
            b.Status.ToString(),
            b.Total,
            clientNames.GetValueOrDefault(b.ClientId, "—")
        )).ToList();

        var days = (await _budgetRepository.GetDailyEventsAsync(query.OperationalUnitId, currentMonthStart, today, cancellationToken))
            .Select(d => new DashboardDayDto(d.Date, d.Opened, d.Approved, d.Rejected))
            .ToList();

        return new GetDashboardSummaryResult(
            currentMonthCount,
            previousMonthCount,
            inNegotiationValue,
            inNegotiationCount,
            approvedProfit,
            approvedCount,
            recentDtos,
            days
        );
    }
}
