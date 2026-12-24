namespace ArkaPro.Order.Application.UseCases.Services.DeactivateService.Contracts;

public record DeactivateServiceCommand(Guid Id, Guid BusinessId);
