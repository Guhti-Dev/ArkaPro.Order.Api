using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.UseCases.Budgets.GetReportsData.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.GetReportsData.Interfaces;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetReportsData.Handlers;

public class GetReportsDataHandler : IGetReportsDataHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly IBudgetRepository _budgetRepository;

    public GetReportsDataHandler(IBusinessDirectory units, IBudgetRepository budgetRepository, ICacheService cache, CacheKeys keys)
    {
        _units = units;
        _budgetRepository = budgetRepository;
        _cache = cache;
        _keys  = keys;
    }

    public async Task<GetReportsDataResult> HandleAsync(
        GetReportsDataQuery query,
        CancellationToken cancellationToken = default)
    {
        var key = await _keys.ForBusinessAsync(query.BusinessId, "reports", new { query.OperationalUnitId }, cancellationToken, CacheArea.Budgets);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.Reports, cancellationToken);
    }

    private async Task<GetReportsDataResult> LoadAsync(
        GetReportsDataQuery query,
        CancellationToken cancellationToken = default)
    {
        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            query.OperationalUnitId, query.BusinessId, cancellationToken);

        if (!ouBelongsToBusiness)
            return new GetReportsDataResult([], [], [], []);

        var rawByDate      = await _budgetRepository.GetBudgetsByCreationDateAsync(query.OperationalUnitId, cancellationToken);
        var rawTopServices = await _budgetRepository.GetTopServicesAsync(query.OperationalUnitId, 10, cancellationToken);
        var rawByMonth     = await _budgetRepository.GetApprovedVolumeByMonthAsync(query.OperationalUnitId, cancellationToken);
        var rawStatusDist  = await _budgetRepository.GetStatusDistributionAsync(query.OperationalUnitId, cancellationToken);

        var budgetsByDate = rawByDate
            .Select(x => new BudgetByDateDto(x.Date.ToString("yyyy-MM-dd"), x.Count))
            .ToList();

        var topServices = rawTopServices
            .Select(x => new TopServiceDto(x.ServiceName, x.Count))
            .ToList();

        var approvedByMonth = rawByMonth
            .Select(x => new ApprovedVolumeByMonthDto($"{x.Year}-{x.Month:D2}", x.Total))
            .ToList();

        var statusDist = rawStatusDist
            .Select(x => new StatusDistributionDto(x.Status, x.Count))
            .ToList();

        return new GetReportsDataResult(budgetsByDate, topServices, approvedByMonth, statusDist);
    }
}
