using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Application.UseCases.Budgets.ResendBudgetSecureCode.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.ResendBudgetSecureCode.Interfaces;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.ResendBudgetSecureCode.Handlers;

/// <summary>
/// Reenvia o mesmo SecureCode atual do orçamento pro e-mail do cliente.
/// NÃO regenera o código — preservar continuidade pra quem já recebeu o link
/// na primeira tentativa. Endpoint anônimo, por isso usa <see cref="Budget.PublicId"/>
/// (não o Id interno).
/// </summary>
public class ResendBudgetSecureCodeHandler : IResendBudgetSecureCodeHandler
{
    private readonly IClientDirectory _clients;
    private readonly IBudgetRepository _budgetRepository;
    private readonly IBudgetSecureCodeNotifier _notifier;

    public ResendBudgetSecureCodeHandler(IClientDirectory clients, 
        IBudgetRepository budgetRepository,
        IBudgetSecureCodeNotifier notifier)
    {
        _clients = clients;
        _budgetRepository = budgetRepository;
        _notifier         = notifier;
    }

    public async Task<ResendBudgetSecureCodeResult> HandleAsync(
        ResendBudgetSecureCodeCommand command,
        CancellationToken cancellationToken = default)
    {
        var budget = await _budgetRepository.GetActiveByPublicIdAsync(command.PublicId, cancellationToken);
        if (budget is null)
            return new ResendBudgetSecureCodeResult(false, null, "Orçamento não encontrado.");

        if (!budget.EnableLinkApproval || string.IsNullOrWhiteSpace(budget.SecureCode))
            return new ResendBudgetSecureCodeResult(false, null, "Este orçamento não exige código de aprovação.");

        var client = await _clients.GetByIdAsync(budget.ClientId, cancellationToken);
        if (client is null)
            return new ResendBudgetSecureCodeResult(false, null, "Cliente do orçamento não encontrado.");

        var email = client.Email;

        if (string.IsNullOrWhiteSpace(email))
            return new ResendBudgetSecureCodeResult(false, null, "Não há e-mail cadastrado para o cliente deste orçamento.");

        await _notifier.NotifyAsync(budget, client, cancellationToken);
        return new ResendBudgetSecureCodeResult(true, MaskEmail(email), null);
    }

    /// <summary>
    /// Mascara local-part do email: "joao.silva@gmail.com" → "j*****a@gmail.com".
    /// Suficiente pra confirmar pro cliente "ok, foi pro email certo" sem
    /// vazar o endereço inteiro num DOM público.
    /// </summary>
    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0) return "***";
        var local  = email[..at];
        var domain = email[(at + 1)..];
        var masked = local.Length switch
        {
            1 => "*",
            2 => $"{local[0]}*",
            _ => $"{local[0]}{new string('*', local.Length - 2)}{local[^1]}",
        };
        return $"{masked}@{domain}";
    }
}
