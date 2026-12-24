using ArkaPro.Order.Application.UseCases.Services.UpdateService.Contracts;

namespace ArkaPro.Order.Application.UseCases.Services.UpdateService.Interfaces;

public interface IUpdateServiceHandler
{
    Task HandleAsync(UpdateServiceCommand command, CancellationToken cancellationToken = default);
}
