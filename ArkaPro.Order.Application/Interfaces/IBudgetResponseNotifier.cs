using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Application.Interfaces;

/// <summary>
/// Avisa no app (sino) os usuários da unidade do orçamento quando o cliente responde
/// pelo link público (aprovou ou recusou). Best-effort: falha só vai para o log, a
/// resposta do cliente não é afetada.
/// </summary>
public interface IBudgetResponseNotifier
{
    /// <param name="response"><see cref="BudgetStatus.Approved"/> ou <see cref="BudgetStatus.Rejected"/>; outro status é ignorado.</param>
    Task NotifyAsync(Budget budget, Guid? businessId, BudgetStatus response, CancellationToken cancellationToken = default);
}
