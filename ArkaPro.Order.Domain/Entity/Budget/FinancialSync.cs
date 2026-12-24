namespace ArkaPro.Order.Domain.Entity.Budget;

/// <summary>
/// Fila de envio ao ArkaPro.Financial.Api: uma linha por orçamento (PublicId, igual em todas as
/// versões). Marcada pendente na MESMA transação de qualquer mudança em orçamento aprovado
/// (aprovação, edição, exclusão); o FinancialSyncDispatcher manda o estado atual e limpa a
/// marca só se nada mudou durante o envio (<see cref="ChangeVersion"/>).
/// </summary>
public class FinancialSync
{
    public Guid BudgetPublicId { get; private set; }
    public bool Pending { get; private set; }
    /// <summary>Sobe a cada marcação: o envio só limpa a pendência da versão que mandou.</summary>
    public long ChangeVersion { get; private set; }
    public int Attempts { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public DateTime? LastSentAt { get; private set; }
    public string? LastOutcome { get; private set; }
    public string? LastError { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private FinancialSync() { }
}
