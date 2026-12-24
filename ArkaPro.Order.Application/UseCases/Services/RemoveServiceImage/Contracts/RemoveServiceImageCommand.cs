namespace ArkaPro.Order.Application.UseCases.Services.RemoveServiceImage.Contracts;

public record RemoveServiceImageCommand(Guid ServiceId, Guid BusinessId);
