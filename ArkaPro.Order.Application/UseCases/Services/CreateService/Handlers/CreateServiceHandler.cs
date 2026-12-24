using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.CreateService.Contracts;
using ArkaPro.Order.Application.UseCases.Services.CreateService.Interfaces;
using ArkaPro.Order.Domain.Entity.Category;
using ArkaPro.Order.Domain.Entity.Service;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Services.CreateService.Handlers;

public class CreateServiceHandler : ICreateServiceHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly IServiceRepository _serviceRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfMeasureRepository _unitOfMeasureRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateServiceHandler(IBusinessDirectory units, 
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

    public async Task<CreateServiceResult> HandleAsync(CreateServiceCommand command, CancellationToken cancellationToken = default)
    {
        if (command.CategoryId is not null && command.NewCategory is not null)
            throw new DomainException("Informe apenas uma categoria: existente ou nova, não ambas.");

        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            command.OperationalUnitId, command.BusinessId, cancellationToken);

        if (!ouBelongsToBusiness)
            throw new DomainException("Unidade operacional não pertence à empresa informada.");

        var unitExists = await _unitOfMeasureRepository.ExistsAsync(command.UnitOfMeasureId, cancellationToken);
        if (!unitExists)
            throw new NotFoundException("Unidade de medida não encontrada.");

        Guid? categoryId = null;

        if (command.NewCategory is not null)
        {
            var newCategory = Category.Create(command.OperationalUnitId, command.NewCategory.Name, command.NewCategory.Description, command.NewCategory.Color);
            await _categoryRepository.AddAsync(newCategory, cancellationToken);
            categoryId = newCategory.Id;
        }
        else if (command.CategoryId is not null)
        {
            var categoryExists = await _categoryRepository.ExistsInOperationalUnitAsync(
                command.CategoryId.Value, command.OperationalUnitId, cancellationToken);

            if (!categoryExists)
                throw new NotFoundException("Categoria não encontrada na unidade operacional.");

            categoryId = command.CategoryId.Value;
        }

        var service = Service.Create(
            command.OperationalUnitId,
            categoryId,
            command.UnitOfMeasureId,
            command.Name,
            command.Description,
            command.Price,
            command.EstimatedDuration);

        await _serviceRepository.AddAsync(service, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        await _invalidator.CatalogChangedAsync(command.BusinessId, cancellationToken);

        return new CreateServiceResult(service.Id, service.Name, service.Price, service.CategoryId);
    }
}
