using ArkaPro.Order.Domain.Common;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Domain.Interfaces;

/// <summary>Dados de autorização de um orçamento (ver <see cref="IBudgetRepository.GetAccessInfoAsync"/>).</summary>
public record BudgetAccessInfo(Guid Id, Guid BusinessId, bool EnableLinkApproval, string? SecureCode);

public interface IBudgetRepository
{
    Task AddAsync(Budget budget, CancellationToken cancellationToken = default);
    Task<int> CountByOperationalUnitAsync(Guid operationalUnitId, CancellationToken cancellationToken = default);
    Task<List<Budget>> GetByOperationalUnitAsync(Guid operationalUnitId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Busca paginada: texto no número do orçamento ou no nome do cliente, período pela
    /// data de criação e status opcional.
    /// </summary>
    Task<PagedList<Budget>> SearchAsync(Guid operationalUnitId, ListFilter filter, BudgetStatus? status, CancellationToken cancellationToken = default);

    /// <summary>Quantidade por status com a mesma busca/período (ignora o filtro de status).</summary>
    Task<Dictionary<BudgetStatus, int>> CountByStatusAsync(Guid operationalUnitId, ListFilter filter, CancellationToken cancellationToken = default);
    Task<Budget?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Budget?> GetActiveByPublicIdAsync(Guid publicId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Só o necessário para autorizar a leitura (empresa dona, aprovação por link e código),
    /// sem itens — consulta leve feita sempre no banco, antes de usar o cache.
    /// Por publicId, devolve a versão ativa.
    /// </summary>
    Task<BudgetAccessInfo?> GetAccessInfoAsync(Guid id, bool byPublicId, CancellationToken cancellationToken = default);

    // Dashboard (sem versões antigas nem excluídos). Períodos em datas de calendário (Brasília).
    /// <summary>Abertos no período (<see cref="Budget.OpenedAt"/>), qualquer status.</summary>
    Task<int> CountOpenedAsync(Guid operationalUnitId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
    /// <summary>Rascunhos e aguardando abertos no período.</summary>
    Task<(decimal Value, int Count)> GetInNegotiationAsync(Guid operationalUnitId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
    /// <summary>Aprovados no período (<see cref="Budget.DecisionDate"/>), mesmo os abertos antes: soma do lucro.</summary>
    Task<(decimal Profit, int Count)> GetApprovedVolumeProfitAsync(Guid operationalUnitId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
    /// <summary>Por dia do período: abertos (pela abertura), aprovados e recusados (pela decisão).</summary>
    Task<List<BudgetDayEvents>> GetDailyEventsAsync(Guid operationalUnitId, DateTime from, DateTime to, CancellationToken cancellationToken = default);
    /// <summary>
    /// Os <paramref name="count"/> mais recentes do período, os mesmos dos cards do dashboard: abertos no período
    /// (qualquer status) ou aprovados no período (mesmo abertos antes). Ordem: último evento (abertura ou decisão).
    /// </summary>
    Task<List<Budget>> GetRecentInPeriodAsync(Guid operationalUnitId, DateTime from, DateTime to, int count, CancellationToken cancellationToken = default);

    Task<List<(DateTime Date, int Count)>> GetBudgetsByCreationDateAsync(Guid operationalUnitId, CancellationToken cancellationToken = default);
    Task<List<(string ServiceName, int Count)>> GetTopServicesAsync(Guid operationalUnitId, int take, CancellationToken cancellationToken = default);
    Task<List<(int Year, int Month, decimal Total)>> GetApprovedVolumeByMonthAsync(Guid operationalUnitId, CancellationToken cancellationToken = default);
    Task<List<(string Status, int Count)>> GetStatusDistributionAsync(Guid operationalUnitId, CancellationToken cancellationToken = default);
}

/// <summary>Eventos de orçamento num dia (dashboard).</summary>
public sealed record BudgetDayEvents(DateTime Date, int Opened, int Approved, int Rejected);
