using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.UpdateCategory.Contracts;
using ArkaPro.Order.Application.UseCases.Categories.UpdateCategory.Interfaces;
using ArkaPro.Order.Domain.Entity.Category;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Categories.UpdateCategory.Handlers;

public class UpdateCategoryHandler : IUpdateCategoryHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateCategoryHandler(IBusinessDirectory units, ICategoryRepository categoryRepository, IUnitOfWork unitOfWork, ICacheInvalidator invalidator)
    {
        _units = units;
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(UpdateCategoryCommand command, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(command.Id, cancellationToken);

        if (category is null || !await _units.OperationalUnitBelongsToBusinessAsync(category.OperationalUnitId, command.BusinessId, cancellationToken))
            throw new NotFoundException("Categoria não encontrada.");

        category.Update(command.Name, command.Description, command.Color);

        if (!string.IsNullOrWhiteSpace(command.Status) &&
            Enum.TryParse<CategoryStatus>(command.Status, ignoreCase: true, out var status))
        {
            if (status == CategoryStatus.Active) category.Activate();
            else category.Deactivate();
        }

        await _unitOfWork.CommitAsync(cancellationToken);
        await _invalidator.CatalogChangedAsync(command.BusinessId, cancellationToken);
    }
}
