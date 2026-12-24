using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetStatus.Contracts;

/// <summary>
/// Comando do prestador autenticado pra avançar um orçamento pendente.
/// Só serve quando <c>EnableLinkApproval=false</c> — orçamentos com aprovação
/// online ativa só podem ser respondidos pelo cliente final via link.
/// </summary>
public record UpdateBudgetStatusCommand(Guid Id, Guid BusinessId, BudgetStatus NewStatus);

public record UpdateBudgetStatusBody(string Status);
