using Microsoft.Extensions.Logging;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Infrastructure.Notifications;

public class BudgetSecureCodeNotifier : IBudgetSecureCodeNotifier
{
    private readonly INotificationClient _notifications;
    private readonly IBusinessDirectory _units;
    private readonly IEmailAppUrls _appUrls;
    private readonly ILogger<BudgetSecureCodeNotifier> _logger;

    public BudgetSecureCodeNotifier(
        INotificationClient notifications,
        IBusinessDirectory units,
        IEmailAppUrls appUrls,
        ILogger<BudgetSecureCodeNotifier> logger)
    {
        _notifications     = notifications;
        _units             = units;
        _appUrls           = appUrls;
        _logger            = logger;
    }

    public async Task NotifyAsync(Budget budget, ClientCard client, CancellationToken cancellationToken = default)
    {
        // Pré-condições: link de aprovação ativo + código presente + cliente com email.
        // Qualquer ausência é "no-op silencioso" — não é erro.
        if (!budget.EnableLinkApproval || string.IsNullOrWhiteSpace(budget.SecureCode))
            return;

        var email = client.Email;

        if (string.IsNullOrWhiteSpace(email))
        {
            _logger.LogInformation(
                "Cliente {ClientId} sem email cadastrado — código do orçamento {BudgetId} não enviado.",
                client.Id, budget.Id);
            return;
        }

        // Nome da empresa pra branding do email — vem do Business (unidade → empresa → perfil).
        var unit = await _units.GetUnitAsync(budget.OperationalUnitId, cancellationToken);
        var businessName = unit?.BusinessName ?? "ArkaPro";

        var clientName = string.IsNullOrWhiteSpace(client.Name) ? "cliente" : client.Name;
        var approvalUrl = $"{_appUrls.PublicAppUrl}/aprovacao/{budget.PublicId}";

        try
        {
            // Só enfileira: a notification-api envia e reenvia sozinha se o provedor falhar
            await _notifications.SendEmailAsync(new NotificationEmailRequest(
                NotificationTemplates.BudgetSecureCode, email, clientName,
                new BudgetSecureCodeEmailData(
                    ClientName:   clientName,
                    BusinessName: businessName,
                    BudgetNumber: budget.Number,
                    BudgetTotal:  budget.Total,
                    ValidUntil:   budget.ValidUntil,
                    SecureCode:   budget.SecureCode!,
                    ApprovalUrl:  approvalUrl),
                Reference: budget.Id.ToString()),
                cancellationToken);
        }
        catch (Exception ex)
        {
            // Best-effort: não relança. Loga pra rastreio + prevenção.
            _logger.LogError(ex,
                "Falha ao pedir o email do código de aprovação para {Email} (orçamento {BudgetId}).",
                email, budget.Id);
        }
    }
}
