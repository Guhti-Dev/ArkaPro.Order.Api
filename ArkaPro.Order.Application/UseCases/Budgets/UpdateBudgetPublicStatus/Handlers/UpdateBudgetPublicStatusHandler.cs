using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetPublicStatus.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetPublicStatus.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetPublicStatus.Handlers;

public class UpdateBudgetPublicStatusHandler : IUpdateBudgetPublicStatusHandler
{
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly IBudgetRepository _budgetRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBudgetResponseNotifier _responseNotifier;

    public UpdateBudgetPublicStatusHandler(IBusinessDirectory units, 
        IBudgetRepository budgetRepository,
        IUnitOfWork unitOfWork, ICacheInvalidator invalidator,
        IBudgetResponseNotifier responseNotifier)
    {
        _units = units;
        _budgetRepository = budgetRepository;
        _unitOfWork       = unitOfWork;
        _invalidator      = invalidator;
        _responseNotifier = responseNotifier;
    }

    public async Task HandleAsync(UpdateBudgetPublicStatusCommand command, CancellationToken cancellationToken = default)
    {
        if (command.NewStatus is not (BudgetStatus.Approved or BudgetStatus.Rejected))
            throw new DomainException("Status inválido para resposta pública.");

        var budget = await _budgetRepository.GetActiveByPublicIdAsync(command.PublicId, cancellationToken)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        if (budget.Status != BudgetStatus.Pending)
            throw new DomainException("Este orçamento não está mais aguardando resposta.");

        // Validação do código de segurança quando a aprovação online exige.
        // Comparação case-insensitive porque o cliente pode digitar minúsculas.
        if (budget.EnableLinkApproval)
        {
            if (string.IsNullOrWhiteSpace(command.SecureCode))
                throw new UnauthorizedException("Código de aprovação é obrigatório.");
            if (!string.Equals(budget.SecureCode, command.SecureCode.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedException("Código de aprovação inválido.");
        }

        budget.UpdateStatus(command.NewStatus, CalendarDate.TodayInBrazil());

        await _unitOfWork.CommitAsync(cancellationToken);
        // Sem BusinessId no comando (acesso público): a empresa vem da unidade do orçamento (em cache)
        var businessId = await _units.GetBusinessIdByOperationalUnitAsync(budget.OperationalUnitId, cancellationToken);
        if (businessId is not null)
            await _invalidator.BudgetChangedAsync(businessId.Value, cancellationToken);

        // Aviso no app (sino) para quem atende o orçamento: aprovado ou recusado — best-effort
        await _responseNotifier.NotifyAsync(budget, businessId, command.NewStatus, cancellationToken);
    }
}
