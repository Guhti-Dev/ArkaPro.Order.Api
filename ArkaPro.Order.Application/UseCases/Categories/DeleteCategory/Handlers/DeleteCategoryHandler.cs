using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.DeleteCategory.Contracts;
using ArkaPro.Order.Application.UseCases.Categories.DeleteCategory.Interfaces;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Categories.DeleteCategory.Handlers;

public class DeleteCategoryHandler : IDeleteCategoryHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteCategoryHandler(IBusinessDirectory units, ICategoryRepository categoryRepository, IUnitOfWork unitOfWork, ICacheInvalidator invalidator)
    {
        _units = units;
        _categoryRepository = categoryRepository;
        _unitOfWork = unitOfWork;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(DeleteCategoryCommand command, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(command.Id, cancellationToken);

        if (category is null || !await _units.OperationalUnitBelongsToBusinessAsync(category.OperationalUnitId, command.BusinessId, cancellationToken))
            throw new NotFoundException("Categoria não encontrada.");

        category.Deactivate();
        await _unitOfWork.CommitAsync(cancellationToken);
        await _invalidator.CatalogChangedAsync(command.BusinessId, cancellationToken);
    }
}
