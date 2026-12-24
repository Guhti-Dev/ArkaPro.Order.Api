namespace ArkaPro.Order.Application.UseCases.Budgets.GetDashboardSummary.Contracts;

public record GetDashboardSummaryQuery(Guid OperationalUnitId, Guid BusinessId);

/// <param name="CurrentMonthCount">Abertos no mês (rascunho, aguardando, aprovado e recusado).</param>
/// <param name="InNegotiationValue">Abertos no mês que seguem em rascunho ou aguardando.</param>
/// <param name="ApprovedVolumeProfit">Aprovados no mês (pela data da aprovação).</param>
public record GetDashboardSummaryResult(
    int CurrentMonthCount,
    int PreviousMonthCount,
    decimal InNegotiationValue,
    int InNegotiationCount,
    decimal ApprovedVolumeProfit,
    int ApprovedVolumeCount,
    List<DashboardBudgetDto> RecentBudgets,
    List<DashboardDayDto> Days
);

/// <summary>
/// Eventos do dia (mês atual, do dia 1 até hoje): <paramref name="Opened"/> = orçamentos abertos no dia
/// (qualquer status hoje); <paramref name="Approved"/>/<paramref name="Rejected"/> = decididos no dia,
/// mesmo os abertos em meses anteriores.
/// </summary>
public record DashboardDayDto(DateTime Date, int Opened, int Approved, int Rejected);

public record DashboardBudgetDto(
    Guid Id,
    string Number,
    string Status,
    decimal Total,
    string ClientName
);
