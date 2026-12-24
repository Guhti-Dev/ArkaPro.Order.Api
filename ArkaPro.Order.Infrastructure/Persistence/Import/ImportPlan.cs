using Microsoft.EntityFrameworkCore;
using ArkaPro.Order.Domain.Entity.UnitOfMeasure;

namespace ArkaPro.Order.Infrastructure.Persistence.Import;

/// <summary>
/// Recorte do Order no banco principal: orçamentos (com itens, materiais e endereços de serviço),
/// divisões, configurações, condições comerciais, catálogo, unidades de medida e a fila do
/// financeiro. Mesmos ids.
/// </summary>
public static class ImportPlan
{
    public static readonly IReadOnlyList<ImportTable> Tables =
    [
        // Endereço de serviço é cópia do orçamento: não é o da pessoa nem o da empresa
        new("ENDERECO", """t."CD_ENDERECO" IN (SELECT "CD_ENDERECO" FROM "ORCAMENTO_ENDERECO")"""),
        new("UNIDADE_MEDIDA"),
        new("CATEGORIA"),
        new("SERVICO"),
        new("ORCAMENTO_SESSAO"),
        new("CONFIGURACAO_ORCAMENTO"),
        new("CONDICAO_COMERCIAL"),
        new("ORCAMENTO"),
        new("ORCAMENTO_ITEM"),
        new("ORCAMENTO_ITEM_MATERIAL"),
        new("ORCAMENTO_ENDERECO"),
        new("FINANCEIRO_SINCRONIZACAO"),
    ];

    /// <summary>Endereço de orçamento compartilhado com pessoa ou empresa sairia duplicado em dois serviços.</summary>
    public const string? PreCheck = """
        SELECT COUNT(*) FROM "ORCAMENTO_ENDERECO" o
         WHERE EXISTS (SELECT 1 FROM "PESSOA_ENDERECO" p WHERE p."CD_ENDERECO" = o."CD_ENDERECO")
            OR EXISTS (SELECT 1 FROM "EMPRESA_ENDERECO" e WHERE e."CD_ENDERECO" = o."CD_ENDERECO")
            OR EXISTS (SELECT 1 FROM "UNIDADE_OPERACIONAL" u WHERE u."CD_ENDERECO" = o."CD_ENDERECO")
        """;

    public const string PreCheckMessage = "há endereço de orçamento compartilhado com pessoa ou empresa no banco principal; o orçamento deveria ter a própria cópia.";

    /// <summary>Banco novo sem importação (ambiente local): cria as unidades de medida padrão.</summary>
    public static async Task AfterImportAsync(AppDbContext db, CancellationToken ct)
    {
        if (await db.UnitsOfMeasure.AnyAsync(ct)) return;
        db.UnitsOfMeasure.AddRange(
            UnitOfMeasure.Create("Metro Quadrado", "m²"),
            UnitOfMeasure.Create("Metro Linear", "m"),
            UnitOfMeasure.Create("Metro Cúbico", "m³"),
            UnitOfMeasure.Create("Unidade", "un"),
            UnitOfMeasure.Create("Verba", "vb"),
            UnitOfMeasure.Create("Hora", "h"),
            UnitOfMeasure.Create("Dia", "dia"));
        await db.SaveChangesAsync(ct);
    }
}
