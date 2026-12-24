namespace ArkaPro.Order.Application.UseCases.Services.UploadServiceImage.Contracts;

public record UploadServiceImageCommand(
    Guid   ServiceId,
    Guid   BusinessId,
    Stream Content);

public record UploadServiceImageResult(string ImageUrl);
