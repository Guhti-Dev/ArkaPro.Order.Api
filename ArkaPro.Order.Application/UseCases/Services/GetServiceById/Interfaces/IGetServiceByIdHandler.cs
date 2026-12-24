using ArkaPro.Order.Application.UseCases.Services.GetServiceById.Contracts;

namespace ArkaPro.Order.Application.UseCases.Services.GetServiceById.Interfaces;

public interface IGetServiceByIdHandler
{
    Task<GetServiceByIdResult> HandleAsync(GetServiceByIdQuery query, CancellationToken cancellationToken = default);
}
