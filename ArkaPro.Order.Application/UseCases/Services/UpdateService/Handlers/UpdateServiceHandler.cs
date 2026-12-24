using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.UpdateService.Contracts;
using ArkaPro.Order.Application.UseCases.Services.UpdateService.Interfaces;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Services.UpdateService.Handlers;

public class UpdateServiceHandler : IUpdateServiceHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly IServiceRepository _serviceRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfMeasureRepository _unitOfMeasureRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateServiceHandler(IBusinessDirectory units, 
        IServiceRepository serviceRepository,
        ICategoryRepository categoryRepository,
        IUnitOfMeasureRepository unitOfMeasureRepository,
        IUnitOfWork unitOfWork, ICacheInvalidator invalidator)
    {
        _units = units;
        _serviceRepository = serviceRepository;
        _categoryRepository = categoryRepository;
        _unitOfMeasureRepository = unitOfMeasureRepository;
        _unitOfWork = unitOfWork;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(UpdateServiceCommand command, CancellationToken cancellationToken = default)
    {
        var service = await _serviceRepository.GetByIdAsync(command.Id, cancellationToken);

        if (service is null || !await _units.OperationalUnitBelongsToBusinessAsync(service.OperationalUnitId, command.BusinessId, cancellationToken))
            throw new NotFoundException("Serviço não encontrado.");

        if (command.CategoryId is not null)
        {
            var categoryExists = await _categoryRepository.ExistsInOperationalUnitAsync(
                command.CategoryId.Value, service.OperationalUnitId, cancellationToken);
            if (!categoryExists)
                throw new NotFoundException("Categoria não encontrada na unidade operacional.");
        }

        var unitExists = await _unitOfMeasureRepository.ExistsAsync(command.UnitOfMeasureId, cancellationToken);
        if (!unitExists)
            throw new NotFoundException("Unidade de medida não encontrada.");

        service.Update(command.Name, command.Description, command.Price, command.EstimatedDuration, command.CategoryId, command.UnitOfMeasureId);

        await _unitOfWork.CommitAsync(cancellationToken);
        await _invalidator.CatalogChangedAsync(command.BusinessId, cancellationToken);
    }
}
