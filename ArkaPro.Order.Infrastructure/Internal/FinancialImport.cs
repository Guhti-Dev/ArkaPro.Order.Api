using Microsoft.EntityFrameworkCore;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Infrastructure.Persistence;

namespace ArkaPro.Order.Infrastructure.Internal;

public sealed record ResyncRequest(List<Guid> PublicIds);

public sealed record ResyncResult(int Queued);

/// <summary>
/// Importação para o Financeiro dos orçamentos fechados antes do módulo: o Financial pergunta
/// quais existem (versão atual Approved/InExecution/Completed das unidades da organização) e pede
/// o reenvio dos que faltam lá. O reenvio só marca a fila (FINANCEIRO_SINCRONIZACAO); o
/// FinancialSyncDispatcher envia e o Financial grava por PublicId (repetir não duplica).
/// </summary>
public sealed class FinancialImport
{
    private static readonly BudgetStatus[] Closed = [BudgetStatus.Approved, BudgetStatus.InExecution, BudgetStatus.Completed];

    private readonly AppDbContext _db;
    private readonly IBusinessDirectory _units;

    public FinancialImport(AppDbContext db, IBusinessDirectory units)
    {
        _db    = db;
        _units = units;
    }

    /// <summary>PublicIds dos orçamentos fechados da organização (a unidade dona vem do Business, em cache).</summary>
    public async Task<List<Guid>> ClosedBudgetsAsync(Guid businessId, CancellationToken ct)
    {
        var rows = await _db.Budgets.AsNoTracking()
            .Where(b => Closed.Contains(b.Status))
            .Select(b => new { b.PublicId, b.OperationalUnitId })
            .Distinct()
            .ToListAsync(ct);

        var mine = new HashSet<Guid>();
        foreach (var unitId in rows.Select(r => r.OperationalUnitId).Distinct())
            if (await _units.GetBusinessIdByOperationalUnitAsync(unitId, ct) == businessId) mine.Add(unitId);

        return rows.Where(r => mine.Contains(r.OperationalUnitId)).Select(r => r.PublicId).Distinct().ToList();
    }

    /// <summary>Marca para envio só os pedidos que são orçamentos fechados desta organização.</summary>
    public async Task<ResyncResult> ResyncAsync(Guid businessId, IReadOnlyCollection<Guid> publicIds, CancellationToken ct)
    {
        if (publicIds.Count == 0) return new ResyncResult(0);
        var allowed = (await ClosedBudgetsAsync(businessId, ct)).Intersect(publicIds).ToArray();
        if (allowed.Length == 0) return new ResyncResult(0);

        await _db.Database.ExecuteSqlRawAsync("""
            INSERT INTO "FINANCEIRO_SINCRONIZACAO"
                ("CD_PUBLICO_ORCAMENTO", "PENDENTE", "VERSAO", "TENTATIVAS", "DT_PROXIMA_TENTATIVA", "DT_CRIACAO")
            SELECT id, TRUE, 1, 0, now(), now() FROM unnest(@ids) AS id
            ON CONFLICT ("CD_PUBLICO_ORCAMENTO") DO UPDATE SET
                "PENDENTE" = TRUE,
                "VERSAO" = "FINANCEIRO_SINCRONIZACAO"."VERSAO" + 1,
                "TENTATIVAS" = 0,
                "DT_PROXIMA_TENTATIVA" = now(),
                "DT_ATUALIZACAO" = now()
            """, [new Npgsql.NpgsqlParameter("ids", allowed)], ct);
        return new ResyncResult(allowed.Length);
    }
}
