using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Infrastructure.Persistence;

namespace ArkaPro.Order.Infrastructure.Internal;

public sealed record PurgeRequest(Guid BusinessId, List<Guid> OperationalUnitIds, List<Guid> UserIds, bool Execute);

public sealed record PurgeStep(string Table, string Label, int Rows);

public sealed record PurgeResult(List<PurgeStep> Steps, List<string> FileKeys);

/// <summary>
/// Exclusão de empresa, parte do Order: orçamentos (todas as versões), divisões, configurações,
/// condições comerciais, catálogo e a fila do financeiro. O Business orquestra e manda as unidades
/// da empresa. A prévia (Execute = false) só conta. UNIDADE_MEDIDA é global e fica.
/// </summary>
public sealed class OrderPurge
{
    // (tabela, rótulo, filtro). Ordem = ordem de exclusão. {{B}} = id da empresa.
    private static readonly (string Table, string Label, string Where)[] Steps =
    [
        ("ORCAMENTO_ITEM_MATERIAL",  "Materiais dos itens de orçamento",     """ "CD_ORCAMENTO_ITEM" IN (SELECT id FROM p_item) """),
        ("ORCAMENTO_ITEM",           "Itens de orçamento",                   """ "CD_ORCAMENTO" IN (SELECT id FROM p_budget) """),
        ("ORCAMENTO_ENDERECO",       "Endereços de serviço dos orçamentos",  """ "CD_ORCAMENTO" IN (SELECT id FROM p_budget) """),
        ("FINANCEIRO_SINCRONIZACAO", "Fila de envio ao Financeiro",          """ "CD_PUBLICO_ORCAMENTO" IN (SELECT "CD_PUBLICO" FROM "ORCAMENTO" WHERE "CD_ORCAMENTO" IN (SELECT id FROM p_budget)) """),
        ("ORCAMENTO",                "Orçamentos (todas as versões)",        """ "CD_ORCAMENTO" IN (SELECT id FROM p_budget) """),
        ("ORCAMENTO_SESSAO",         "Divisões de orçamento (ambientes)",    """ "CD_EMPRESA" = {{B}} """),
        ("SERVICO",                  "Serviços",                             """ "CD_UNIDADE_OPERACIONAL" IN (SELECT id FROM p_ou) """),
        ("CATEGORIA",                "Categorias",                           """ "CD_UNIDADE_OPERACIONAL" IN (SELECT id FROM p_ou) """),
        ("CONFIGURACAO_ORCAMENTO",   "Configurações de orçamento",           """ "CD_EMPRESA" = {{B}} """),
        ("CONDICAO_COMERCIAL",       "Condições comerciais",                 """ "CD_EMPRESA" = {{B}} """),
        ("ENDERECO",                 "Endereços de serviço",                 """ "CD_ENDERECO" IN (SELECT id FROM p_address) """),
    ];

    private const string ScopeSql = """
        CREATE TEMP TABLE p_ou ON COMMIT DROP AS SELECT unnest({{OU}}) AS id;
        CREATE TEMP TABLE p_budget ON COMMIT DROP AS
            SELECT "CD_ORCAMENTO" AS id FROM "ORCAMENTO" WHERE "CD_UNIDADE_OPERACIONAL" IN (SELECT id FROM p_ou);
        CREATE TEMP TABLE p_item ON COMMIT DROP AS
            SELECT "CD_ORCAMENTO_ITEM" AS id FROM "ORCAMENTO_ITEM" WHERE "CD_ORCAMENTO" IN (SELECT id FROM p_budget);
        CREATE TEMP TABLE p_address ON COMMIT DROP AS
            SELECT DISTINCT a."CD_ENDERECO" AS id FROM "ORCAMENTO_ENDERECO" a WHERE a."CD_ORCAMENTO" IN (SELECT id FROM p_budget)
               AND NOT EXISTS (SELECT 1 FROM "ORCAMENTO_ENDERECO" r WHERE r."CD_ENDERECO" = a."CD_ENDERECO" AND r."CD_ORCAMENTO" NOT IN (SELECT id FROM p_budget));
        """;

    // Imagens dos serviços que saem: o Business apaga no storage depois do commit
    private const string FilesSql = """
        SELECT "URL_IMAGEM" FROM "SERVICO" WHERE "CD_UNIDADE_OPERACIONAL" IN (SELECT id FROM p_ou) AND "URL_IMAGEM" IS NOT NULL
        """;

    private readonly AppDbContext _db;
    private readonly ICacheInvalidator _invalidator;
    private readonly ILogger<OrderPurge> _logger;

    public OrderPurge(AppDbContext db, ICacheInvalidator invalidator, ILogger<OrderPurge> logger)
    {
        _db          = db;
        _invalidator = invalidator;
        _logger      = logger;
    }

    public async Task<PurgeResult> RunAsync(PurgeRequest request, CancellationToken ct)
    {
        // Ids vão como literais: CREATE TABLE AS não aceita parâmetro. Guid formatado = sem injeção.
        static string Uuids(IEnumerable<Guid>? ids) =>
            $"ARRAY[{string.Join(",", (ids ?? []).Distinct().Select(i => $"'{i}'"))}]::uuid[]";
        string Sql(string sql) => sql
            .Replace("{{B}}", $"'{request.BusinessId}'::uuid")
            .Replace("{{OU}}", Uuids(request.OperationalUnitIds));

        var conn = (NpgsqlConnection)_db.Database.GetDbConnection();
        var openedHere = conn.State != System.Data.ConnectionState.Open;
        if (openedHere) await conn.OpenAsync(ct);
        try
        {
            await using var tx = await conn.BeginTransactionAsync(ct);
            await ExecAsync(conn, tx, Sql(ScopeSql), ct);

            var files = await ListAsync<string>(conn, tx, FilesSql, ct);
            var steps = new List<PurgeStep>();
            foreach (var (table, label, where) in Steps)
            {
                var rows = request.Execute
                    ? await ExecAsync(conn, tx, Sql($"""DELETE FROM "{table}" WHERE {where}"""), ct)
                    : (int)await ScalarAsync<long>(conn, tx, Sql($"""SELECT COUNT(*) FROM "{table}" WHERE {where}"""), ct);
                steps.Add(new PurgeStep(table, label, rows));
            }

            if (!request.Execute)
            {
                await tx.RollbackAsync(ct);
                return new PurgeResult(steps, files);
            }

            await tx.CommitAsync(ct);
            _logger.LogWarning("Empresa {BusinessId}: orçamentos e catálogo EXCLUÍDOS ({Rows} linhas).", request.BusinessId, steps.Sum(s => s.Rows));

            await _invalidator.BudgetChangedAsync(request.BusinessId, CancellationToken.None);
            await _invalidator.CatalogChangedAsync(request.BusinessId, CancellationToken.None);
            await _invalidator.ServiceImageChangedAsync(request.BusinessId, CancellationToken.None);
            await _invalidator.SectionsChangedAsync(request.BusinessId, CancellationToken.None);
            return new PurgeResult(steps, files);
        }
        finally
        {
            if (openedHere) await conn.CloseAsync();
        }
    }

    private static async Task<int> ExecAsync(NpgsqlConnection conn, DbTransaction tx, string sql, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn, (NpgsqlTransaction)tx) { CommandTimeout = 120 };
        return await cmd.ExecuteNonQueryAsync(ct);
    }

    private static async Task<T?> ScalarAsync<T>(NpgsqlConnection conn, DbTransaction tx, string sql, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn, (NpgsqlTransaction)tx) { CommandTimeout = 120 };
        var value = await cmd.ExecuteScalarAsync(ct);
        return value is null or DBNull ? default : (T)value;
    }

    private static async Task<List<T>> ListAsync<T>(NpgsqlConnection conn, DbTransaction tx, string sql, CancellationToken ct)
    {
        await using var cmd = new NpgsqlCommand(sql, conn, (NpgsqlTransaction)tx) { CommandTimeout = 120 };
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        var list = new List<T>();
        while (await reader.ReadAsync(ct)) list.Add(reader.GetFieldValue<T>(0));
        return list;
    }
}
