using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Infrastructure.Financial;
using ArkaPro.Order.Infrastructure.Persistence;
using ArkaPro.Order.Infrastructure.Settings;

namespace ArkaPro.Order.Api.Jobs;

/// <summary>
/// Esvazia a fila FINANCEIRO_SINCRONIZACAO: para cada orçamento marcado, manda ao Financeiro o
/// estado da versão atual (Approved/InExecution/Completed → "Approved"; Deleted → "Deleted";
/// os outros saem da fila sem envio). Falha → nova tentativa com espera crescente (até 6 h).
/// A pendência só é limpa se o orçamento não mudou durante o envio (VERSAO igual).
/// </summary>
public sealed class FinancialSyncDispatcher : BackgroundService
{
    private const int BatchSize = 50;
    private static readonly TimeSpan MaxDelay = TimeSpan.FromHours(6);

    private readonly IServiceScopeFactory _scopes;
    private readonly FinancialSettings _settings;
    private readonly ILogger<FinancialSyncDispatcher> _logger;

    public FinancialSyncDispatcher(IServiceScopeFactory scopes, IOptions<FinancialSettings> settings, ILogger<FinancialSyncDispatcher> logger)
    {
        _scopes   = scopes;
        _settings = settings.Value;
        _logger   = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(_settings.BaseUrl) || string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            _logger.LogWarning("Financial__BaseUrl/ApiKey vazios: orçamentos aprovados ficam na fila até configurar.");
            return;
        }

        var interval = TimeSpan.FromSeconds(Math.Clamp(_settings.PollSeconds, 2, 300));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var sent = await RunOnceAsync(stoppingToken);
                if (sent == BatchSize) continue;   // fila cheia (carga inicial): segue sem esperar
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Envio ao Financeiro: falha na varredura da fila.");
            }
            try { await Task.Delay(interval, stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }

    public async Task<int> RunOnceAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var client = scope.ServiceProvider.GetRequiredService<FinancialClient>();
        var units = scope.ServiceProvider.GetRequiredService<IBusinessDirectory>();
        var clients = scope.ServiceProvider.GetRequiredService<IClientDirectory>();

        var now = DateTime.UtcNow;
        var due = await db.FinancialSyncs.AsNoTracking()
            .Where(s => s.Pending && s.NextAttemptAt <= now)
            .OrderBy(s => s.NextAttemptAt)
            .Take(BatchSize)
            .ToListAsync(ct);

        foreach (var item in due)
        {
            string outcome;
            try
            {
                var payload = await BuildAsync(db, units, clients, item.BudgetPublicId, ct);
                outcome = payload is null ? "skipped" : (await client.SyncBudgetAsync(payload, ct)).Outcome;
            }
            catch (Exception ex) when (ex is FinancialServiceException or PeerServiceException)
            {
                // Financeiro, Business ou Customer fora: tenta de novo depois (nada se perde)
                var attempts = item.Attempts + 1;
                var delay = TimeSpan.FromSeconds(Math.Min(MaxDelay.TotalSeconds, 30 * Math.Pow(2, Math.Min(attempts - 1, 12))));
                var error = ex.Message.Length <= 500 ? ex.Message : ex.Message[..500];
                var failedAt = DateTime.UtcNow;
                var nextAt = failedAt.Add(delay);   // valores prontos: o EF não traduz DateTime.UtcNow.Add() no UPDATE
                await db.FinancialSyncs
                    .Where(s => s.BudgetPublicId == item.BudgetPublicId && s.ChangeVersion == item.ChangeVersion)
                    .ExecuteUpdateAsync(u => u
                        .SetProperty(s => s.Attempts, attempts)
                        .SetProperty(s => s.NextAttemptAt, nextAt)
                        .SetProperty(s => s.LastError, error)
                        .SetProperty(s => s.UpdatedAt, failedAt), ct);
                if (attempts is 1 or 5 or 10)
                    _logger.LogWarning("Orçamento {PublicId} não foi para o Financeiro (tentativa {Attempts}, de novo em {Delay}): {Error}",
                        item.BudgetPublicId, attempts, delay, error);
                continue;
            }

            var sentAt = DateTime.UtcNow;
            await db.FinancialSyncs
                .Where(s => s.BudgetPublicId == item.BudgetPublicId && s.ChangeVersion == item.ChangeVersion)
                .ExecuteUpdateAsync(u => u
                    .SetProperty(s => s.Pending, false)
                    .SetProperty(s => s.Attempts, 0)
                    .SetProperty(s => s.LastSentAt, sentAt)
                    .SetProperty(s => s.LastOutcome, outcome)
                    .SetProperty(s => s.LastError, (string?)null)
                    .SetProperty(s => s.UpdatedAt, sentAt), ct);
        }
        return due.Count;
    }

    /// <summary>Versão atual do orçamento no formato do Financeiro; null = não vai (não aprovado).</summary>
    private static async Task<FinancialBudgetPayload?> BuildAsync(
        AppDbContext db, IBusinessDirectory units, IClientDirectory clients, Guid publicId, CancellationToken ct)
    {
        var budget = await db.Budgets.AsNoTracking()
            .Include(b => b.Items)
            .Where(b => b.PublicId == publicId && b.Status != BudgetStatus.Superseded)
            .OrderByDescending(b => b.CreatedAt)
            .FirstOrDefaultAsync(ct);
        if (budget is null) return null;

        var status = budget.Status switch
        {
            BudgetStatus.Approved or BudgetStatus.InExecution or BudgetStatus.Completed => "Approved",
            BudgetStatus.Deleted => "Deleted",
            _ => null,
        };
        if (status is null) return null;

        // Empresa da unidade vem do Business (em cache)
        var businessId = await units.GetBusinessIdByOperationalUnitAsync(budget.OperationalUnitId, ct);
        if (businessId is null) return null;   // unidade apagada

        // Cliente: cadastro atual no Customer; se sumiu, o que ficou congelado no orçamento
        var live = await clients.GetByIdAsync(budget.ClientId, ct);
        var client = live is not null
            ? BudgetPartySnapshot.BuildClient(budget.ClientId, live)
            : BudgetPartySnapshot.DeserializeClient(budget.ClientSnapshot) ?? BudgetPartySnapshot.BuildClient(budget.ClientId, null);

        var items = budget.Items.OrderBy(i => i.SortOrder)
            .Select(i => new FinancialBudgetItem(
                string.IsNullOrWhiteSpace(i.ServiceNameSnapshot) ? (i.Description ?? "Item") : i.ServiceNameSnapshot,
                i.Quantity, i.UnitPrice, i.FinalPrice, i.ServiceId))
            .ToList();

        return new FinancialBudgetPayload(
            businessId.Value, budget.OperationalUnitId, budget.PublicId, budget.Id, budget.Number, status,
            budget.ClientId, string.IsNullOrWhiteSpace(client.Name) ? "Cliente" : client.Name,
            client.Document, client.Email, client.Phone,
            budget.Total, budget.Payment, budget.PaymentType?.ToString(), budget.DecisionDate, budget.Description, items);
    }
}
