using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.SendBudgetByEmail.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.SendBudgetByEmail.Interfaces;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.SendBudgetByEmail.Handlers;

public class SendBudgetByEmailHandler : ISendBudgetByEmailHandler
{
    private readonly IClientDirectory _clients;
    private readonly IBusinessDirectory _units;
    private readonly IBudgetRepository _budgetRepository;
    private readonly INotificationClient _notifications;
    private readonly IEmailAppUrls _appUrls;

    public SendBudgetByEmailHandler(IClientDirectory clients, IBusinessDirectory units, 
        IBudgetRepository budgetRepository,
        INotificationClient notifications,
        IEmailAppUrls appUrls)
    {
        _clients = clients;
        _units = units;
        _budgetRepository  = budgetRepository;
        _notifications     = notifications;
        _appUrls           = appUrls;
    }

    public async Task<SendBudgetByEmailResult> HandleAsync(SendBudgetByEmailCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.RecipientEmail))
            throw new DomainException("Informe um e-mail de destino.");
        if (string.IsNullOrWhiteSpace(command.PdfBase64))
            throw new DomainException("PDF ausente.");

        // Sanity check: garante que o base64 está limpo (sem prefixo data: URL)
        var pdfContent = command.PdfBase64;
        var commaIdx = pdfContent.IndexOf(',');
        if (pdfContent.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && commaIdx > 0)
            pdfContent = pdfContent[(commaIdx + 1)..];

        var budget = await _budgetRepository.GetByIdAsync(command.BudgetId, cancellationToken)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        // Multi-tenant: garante que a OU do budget pertence ao business do user
        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            budget.OperationalUnitId, command.BusinessId, cancellationToken);
        if (!ouBelongsToBusiness)
            throw new NotFoundException("Orçamento não encontrado.");

        var client  = await _clients.GetByIdAsync(budget.ClientId, cancellationToken);
        var clientName = client?.Name ?? "cliente";

        // Nome da empresa pra branding — vem do profile, com fallback defensivo.
        var businessInfo = await _units.GetUnitAsync(
            budget.OperationalUnitId, cancellationToken);
        var profile = businessInfo is not null
            ? await _units.GetCardAsync(businessInfo.BusinessId, cancellationToken)
            : null;
        var businessName = profile?.Name ?? businessInfo?.BusinessName ?? "ArkaPro";

        var approvalUrl = $"{_appUrls.PublicAppUrl}/aprovacao/{budget.PublicId}";
        var recipient = command.RecipientEmail.Trim();

        var attachment = new NotificationAttachment(
            FileName:      string.IsNullOrWhiteSpace(command.FileName) ? $"orcamento-{budget.Number}.pdf" : command.FileName,
            ContentBase64: pdfContent,
            ContentType:   "application/pdf");

        // O usuário está esperando: a notification-api tenta na hora e devolve o resultado.
        // Se o provedor falhar de forma temporária, o e-mail fica na fila (reenvio automático).
        NotificationSendResult result;
        try
        {
            result = await _notifications.SendEmailAsync(new NotificationEmailRequest(
                NotificationTemplates.BudgetShare, recipient, clientName,
                new BudgetShareEmailData(
                    ClientName:         clientName,
                    BusinessName:       businessName,
                    BudgetNumber:       budget.Number,
                    BudgetTotal:        budget.Total,
                    ValidUntil:         budget.ValidUntil,
                    ApprovalUrl:        approvalUrl,
                    RequiresSecureCode: budget.EnableLinkApproval,
                    CustomMessage:      command.CustomMessage),
                Attachments:     new[] { attachment },
                Reference:       budget.Id.ToString(),
                WaitForDelivery: true),
                cancellationToken);
        }
        catch (NotificationException ex) when (ex.Rejected)
        {
            throw new DomainException(ex.Message);
        }
        catch (NotificationException)
        {
            // Serviço fora do ar (o cliente já registrou o motivo no log)
            throw new DomainException("Não foi possível enviar o e-mail agora. Tente novamente em instantes.");
        }

        // Recusa definitiva do provedor (o motivo fica no histórico da notification-api)
        if (result.IsFailed)
            throw new DomainException($"O e-mail para {recipient} foi recusado. Confira o endereço e tente de novo.");

        return new SendBudgetByEmailResult(recipient, Queued: result.IsQueued);
    }
}
