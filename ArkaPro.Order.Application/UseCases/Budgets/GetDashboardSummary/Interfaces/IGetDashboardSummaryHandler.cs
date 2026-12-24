using ArkaPro.Order.Application.UseCases.Budgets.GetDashboardSummary.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetDashboardSummary.Interfaces;

public interface IGetDashboardSummaryHandler
{
    Task<GetDashboardSummaryResult> HandleAsync(GetDashboardSummaryQuery query, CancellationToken cancellationToken = default);
}
