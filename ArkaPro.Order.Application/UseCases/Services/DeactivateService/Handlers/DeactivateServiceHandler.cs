using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.DeactivateService.Contracts;
using ArkaPro.Order.Application.UseCases.Services.DeactivateService.Interfaces;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Services.DeactivateService.Handlers;

public class DeactivateServiceHandler : IDeactivateServiceHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly IServiceRepository _serviceRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeactivateServiceHandler(IBusinessDirectory units, IServiceRepository serviceRepository, IUnitOfWork unitOfWork, ICacheInvalidator invalidator)
    {
        _units = units;
        _serviceRepository = serviceRepository;
        _unitOfWork = unitOfWork;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(DeactivateServiceCommand command, CancellationToken cancellationToken = default)
    {
        var service = await _serviceRepository.GetByIdAsync(command.Id, cancellationToken);

        if (service is null || !await _units.OperationalUnitBelongsToBusinessAsync(service.OperationalUnitId, command.BusinessId, cancellationToken))
            throw new NotFoundException("Serviço não encontrado.");

        service.Deactivate();
        await _unitOfWork.CommitAsync(cancellationToken);
        await _invalidator.CatalogChangedAsync(command.BusinessId, cancellationToken);
    }
}
