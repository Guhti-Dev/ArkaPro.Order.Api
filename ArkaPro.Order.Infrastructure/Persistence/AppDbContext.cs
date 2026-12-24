using Microsoft.EntityFrameworkCore;
using ArkaPro.Order.Domain.Entity.Address;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Entity.Category;
using ArkaPro.Order.Domain.Entity.UnitOfMeasure;

using ArkaPro.Order.Infrastructure.Persistence.Import;

namespace ArkaPro.Order.Infrastructure.Persistence;

/// <summary>Banco ARKAPRO_ORDER: orçamentos, catálogo, configurações do orçamento e fila do financeiro.</summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<BudgetAddress> BudgetAddresses => Set<BudgetAddress>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<Domain.Entity.Service.Service> Services => Set<Domain.Entity.Service.Service>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<BudgetItem> BudgetItems => Set<BudgetItem>();
    public DbSet<BudgetItemMaterial> BudgetItemMaterials => Set<BudgetItemMaterial>();
    public DbSet<BudgetSettings> BudgetSettings => Set<BudgetSettings>();
    public DbSet<CommercialTerms> CommercialTerms => Set<CommercialTerms>();
    public DbSet<BudgetSection> BudgetSections => Set<BudgetSection>();
    public DbSet<FinancialSync> FinancialSyncs => Set<FinancialSync>();
    public DbSet<ImportRun> ImportRuns => Set<ImportRun>();

    /// <summary>Status em que o orçamento existe no Financeiro (título a receber) ou acabou de sair dele.</summary>
    private static readonly BudgetStatus[] FinancialStatuses =
        [BudgetStatus.Approved, BudgetStatus.InExecution, BudgetStatus.Completed, BudgetStatus.Deleted];

    /// <summary>
    /// Orçamento aprovado mudou (aprovação, edição, exclusão)? Marca o envio ao Financeiro na
    /// mesma transação: se o commit sair, o envio sai (o dispatcher reenvia até dar certo).
    /// </summary>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var publicIds = ChangeTracker.Entries<Budget>()
            .Where(e => e.State is EntityState.Added or EntityState.Modified)
            .Where(e => FinancialStatuses.Contains(e.Entity.Status)
                        || (e.State == EntityState.Modified && FinancialStatuses.Contains(e.Property(b => b.Status).OriginalValue)))
            .Select(e => e.Entity.PublicId)
            .Distinct()
            .ToArray();
        if (publicIds.Length == 0) return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        var ownTransaction = Database.CurrentTransaction is null;
        await using var tx = ownTransaction ? await Database.BeginTransactionAsync(cancellationToken) : null;
        var rows = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        await Database.ExecuteSqlRawAsync("""
            INSERT INTO "FINANCEIRO_SINCRONIZACAO"
                ("CD_PUBLICO_ORCAMENTO", "PENDENTE", "VERSAO", "TENTATIVAS", "DT_PROXIMA_TENTATIVA", "DT_CRIACAO")
            SELECT id, TRUE, 1, 0, now(), now() FROM unnest(@ids) AS id
            ON CONFLICT ("CD_PUBLICO_ORCAMENTO") DO UPDATE SET
                "PENDENTE" = TRUE,
                "VERSAO" = "FINANCEIRO_SINCRONIZACAO"."VERSAO" + 1,
                "TENTATIVAS" = 0,
                "DT_PROXIMA_TENTATIVA" = now(),
                "DT_ATUALIZACAO" = now()
            """, [new Npgsql.NpgsqlParameter("ids", publicIds)], cancellationToken);
        if (tx is not null) await tx.CommitAsync(cancellationToken);
        return rows;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Nomes de tabelas/colunas em pt-BR (MAIÚSCULAS) — ver DatabaseNames.cs.
        DatabaseNames.Apply(modelBuilder);
    }
}
