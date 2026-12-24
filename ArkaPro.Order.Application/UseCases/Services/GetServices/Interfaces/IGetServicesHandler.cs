using ArkaPro.Order.Application.UseCases.Services.GetServices.Contracts;

namespace ArkaPro.Order.Application.UseCases.Services.GetServices.Interfaces;

public interface IGetServicesHandler
{
    Task<GetServicesResult> HandleAsync(GetServicesQuery query, CancellationToken cancellationToken = default);
}
