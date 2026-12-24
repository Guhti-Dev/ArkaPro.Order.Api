using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetStatus.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetStatus.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetStatus.Handlers;

public class UpdateBudgetStatusHandler : IUpdateBudgetStatusHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly IBudgetRepository _budgetRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateBudgetStatusHandler(IBusinessDirectory units, 
        IBudgetRepository budgetRepository,
        IUnitOfWork unitOfWork, ICacheInvalidator invalidator)
    {
        _units = units;
        _budgetRepository = budgetRepository;
        _unitOfWork       = unitOfWork;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(UpdateBudgetStatusCommand command, CancellationToken cancellationToken = default)
    {
        if (command.NewStatus is not (BudgetStatus.Approved or BudgetStatus.Rejected))
            throw new DomainException("Transição de status inválida. Use Approved ou Rejected.");

        var budget = await _budgetRepository.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        // Multi-tenant — garante que a OU do budget pertence ao business do user
        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            budget.OperationalUnitId, command.BusinessId, cancellationToken);
        if (!ouBelongsToBusiness)
            throw new NotFoundException("Orçamento não encontrado.");

        if (budget.Status != BudgetStatus.Pending)
            throw new DomainException("Apenas orçamentos aguardando podem ser aprovados ou recusados.");

        // Regra dura: quando o Link de aprovação está ativo, o orçamento foi
        // criado pra ser respondido pelo cliente final via link. O prestador
        // não pode atalhar essa decisão — se quiser, primeiro desativa o Link
        // de aprovação editando o orçamento.
        if (budget.EnableLinkApproval)
            throw new DomainException(
                "Este orçamento foi configurado com Link de aprovação para o cliente. " +
                "Desative o Link de aprovação na edição antes de aprovar ou recusar manualmente.");

        budget.UpdateStatus(command.NewStatus, CalendarDate.TodayInBrazil());

        await _unitOfWork.CommitAsync(cancellationToken);
        await _invalidator.BudgetChangedAsync(command.BusinessId, cancellationToken);
    }
}
