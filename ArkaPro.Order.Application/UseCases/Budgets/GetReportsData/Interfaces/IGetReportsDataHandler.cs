using ArkaPro.Order.Application.UseCases.Budgets.GetReportsData.Contracts;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetReportsData.Interfaces;

public interface IGetReportsDataHandler
{
    Task<GetReportsDataResult> HandleAsync(GetReportsDataQuery query, CancellationToken cancellationToken = default);
}
