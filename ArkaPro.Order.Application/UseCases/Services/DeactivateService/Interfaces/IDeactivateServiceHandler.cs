using ArkaPro.Order.Application.UseCases.Services.DeactivateService.Contracts;

namespace ArkaPro.Order.Application.UseCases.Services.DeactivateService.Interfaces;

public interface IDeactivateServiceHandler
{
    Task HandleAsync(DeactivateServiceCommand command, CancellationToken cancellationToken = default);
}
