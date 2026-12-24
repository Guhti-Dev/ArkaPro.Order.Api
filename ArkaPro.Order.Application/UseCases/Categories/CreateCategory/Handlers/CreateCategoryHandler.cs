using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.CreateCategory.Contracts;
using ArkaPro.Order.Application.UseCases.Categories.CreateCategory.Interfaces;
using ArkaPro.Order.Domain.Entity.Category;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Categories.CreateCategory.Handlers;

public class CreateCategoryHandler : ICreateCategoryHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateCategoryHandler(IBusinessDirectory units, ICategoryRepository categoryRepository, IUnitOfWork unitOfWork, ICacheInvalidator invalidator)
    {
        _units = units;
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
        _invalidator = invalidator;
    }

    public async Task<CreateCategoryResult> HandleAsync(CreateCategoryCommand command, CancellationToken cancellationToken = default)
    {
        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            command.OperationalUnitId, command.BusinessId, cancellationToken);

        if (!ouBelongsToBusiness)
            throw new DomainException("Unidade operacional não pertence à empresa informada.");

        var category = Category.Create(command.OperationalUnitId, command.Name, command.Description, command.Color);

        await _categoryRepository.AddAsync(category, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        await _invalidator.CatalogChangedAsync(command.BusinessId, cancellationToken);

        return new CreateCategoryResult(category.Id, category.Name, category.Description, category.Color);
    }
}
