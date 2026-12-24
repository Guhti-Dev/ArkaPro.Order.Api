using Microsoft.Extensions.Logging;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Infrastructure.Notifications;

public class BudgetResponseNotifier : IBudgetResponseNotifier
{
    private readonly INotificationClient _notifications;
    private readonly IBusinessDirectory _units;
    private readonly IClientDirectory _clientRepository;
    private readonly ILogger<BudgetResponseNotifier> _logger;

    public BudgetResponseNotifier(
        INotificationClient notifications,
        IBusinessDirectory units,
        IClientDirectory clientRepository,
        ILogger<BudgetResponseNotifier> logger)
    {
        _notifications    = notifications;
        _units            = units;
        _clientRepository = clientRepository;
        _logger           = logger;
    }

    public async Task NotifyAsync(Budget budget, Guid? businessId, BudgetStatus response, CancellationToken cancellationToken = default)
    {
        var template = response switch
        {
            BudgetStatus.Approved => NotificationTemplates.BudgetApproved,
            BudgetStatus.Rejected => NotificationTemplates.BudgetRejected,
            _ => null,
        };
        if (template is null) return;

        try
        {
            // Quem recebe: os usuários da unidade do orçamento (o orçamento não guarda quem o criou)
            // (equipe no Business; só os usuários ativos, no Customer)
            var staff = await _units.GetStaffUserIdsAsync(budget.OperationalUnitId, cancellationToken);
            var recipients = await _clientRepository.FilterActiveUsersAsync(staff, cancellationToken);
            if (recipients.Count == 0)
            {
                _logger.LogInformation("Orçamento {BudgetId} respondido ({Response}), mas a unidade não tem usuários ativos para avisar.",
                    budget.Id, response);
                return;
            }

            await _notifications.SendInAppAsync(new InAppNotificationRequest(
                template,
                recipients,
                businessId,
                new BudgetResponseData(budget.Id, budget.Number, await ClientNameAsync(budget, cancellationToken), budget.Total),
                Reference:      budget.Id.ToString(),
                IdempotencyKey: $"{template}:{budget.Id}"),
                cancellationToken);
        }
        catch (Exception ex)
        {
            // Best-effort: a resposta do cliente já foi gravada; o aviso não pode desfazê-la
            _logger.LogError(ex, "Falha ao criar a notificação '{Template}' do orçamento {BudgetId}.", template, budget.Id);
        }
    }

    /// <summary>Nome como aparece no orçamento (snapshot); orçamentos antigos buscam o cadastro.</summary>
    private async Task<string?> ClientNameAsync(Budget budget, CancellationToken cancellationToken)
    {
        var snapshot = BudgetPartySnapshot.DeserializeClient(budget.ClientSnapshot);
        if (!string.IsNullOrWhiteSpace(snapshot?.Name) && snapshot.Name != "—") return snapshot.Name;

        var client = await _clientRepository.GetByIdAsync(budget.ClientId, cancellationToken);
        return client?.Name;
    }
}
