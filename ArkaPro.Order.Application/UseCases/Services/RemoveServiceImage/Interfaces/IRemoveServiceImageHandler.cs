using ArkaPro.Order.Application.UseCases.Services.RemoveServiceImage.Contracts;

namespace ArkaPro.Order.Application.UseCases.Services.RemoveServiceImage.Interfaces;

public interface IRemoveServiceImageHandler
{
    Task HandleAsync(RemoveServiceImageCommand command, CancellationToken cancellationToken = default);
}
