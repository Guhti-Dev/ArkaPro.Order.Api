using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.DeleteBudget.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.DeleteBudget.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.DeleteBudget.Handlers;

public class DeleteBudgetHandler : IDeleteBudgetHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly IBudgetRepository _budgetRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteBudgetHandler(IBusinessDirectory units, 
        IBudgetRepository budgetRepository,
        IUnitOfWork unitOfWork, ICacheInvalidator invalidator)
    {
        _units = units;
        _budgetRepository = budgetRepository;
        _unitOfWork       = unitOfWork;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(DeleteBudgetCommand command, CancellationToken cancellationToken = default)
    {
        var budget = await _budgetRepository.GetActiveByPublicIdAsync(command.Id, cancellationToken)
                     ?? await _budgetRepository.GetByIdAsync(command.Id, cancellationToken);

        // Id de uma versão antiga (Superseded): exclui a versão atual do mesmo orçamento,
        // senão a antiga ficaria "Deleted" e a atual continuaria valendo
        if (budget is { Status: BudgetStatus.Superseded })
            budget = await _budgetRepository.GetActiveByPublicIdAsync(budget.PublicId, cancellationToken) ?? budget;

        if (budget is null)
            throw new NotFoundException("Orçamento não encontrado.");

        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            budget.OperationalUnitId, command.BusinessId, cancellationToken);
        if (!ouBelongsToBusiness)
            throw new NotFoundException("Orçamento não encontrado.");

        budget.MarkAsDeleted();
        await _unitOfWork.CommitAsync(cancellationToken);
        await _invalidator.BudgetChangedAsync(command.BusinessId, cancellationToken);
    }
}
