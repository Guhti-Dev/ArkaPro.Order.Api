using ArkaPro.Order.Application.UseCases.Services.CreateService.Contracts;

namespace ArkaPro.Order.Application.UseCases.Services.CreateService.Interfaces;

public interface ICreateServiceHandler
{
    Task<CreateServiceResult> HandleAsync(CreateServiceCommand command, CancellationToken cancellationToken = default);
}
