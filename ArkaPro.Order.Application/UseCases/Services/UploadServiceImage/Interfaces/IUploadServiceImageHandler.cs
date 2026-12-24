using ArkaPro.Order.Application.UseCases.Services.UploadServiceImage.Contracts;

namespace ArkaPro.Order.Application.UseCases.Services.UploadServiceImage.Interfaces;

public interface IUploadServiceImageHandler
{
    Task<UploadServiceImageResult> HandleAsync(
        UploadServiceImageCommand command,
        CancellationToken cancellationToken = default);
}
