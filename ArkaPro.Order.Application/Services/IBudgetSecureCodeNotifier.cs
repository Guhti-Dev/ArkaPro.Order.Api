using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Application.Interfaces;

namespace ArkaPro.Order.Application.Services;

/// <summary>
/// Orquestra o envio do email com o código de aprovação ao cliente. Best-effort:
/// se o cliente não tem email ou o envio falha, loga e segue — não bloqueia
/// criação/edição do orçamento.
/// </summary>
public interface IBudgetSecureCodeNotifier
{
    Task NotifyAsync(Budget budget, ClientCard client, CancellationToken cancellationToken = default);
}
