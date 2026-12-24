using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Infrastructure.Persistence.Configurations;

public class FinancialSyncConfiguration : IEntityTypeConfiguration<FinancialSync>
{
    public void Configure(EntityTypeBuilder<FinancialSync> builder)
    {
        builder.HasKey(s => s.BudgetPublicId);
        builder.Property(s => s.BudgetPublicId).ValueGeneratedNever();
        builder.Property(s => s.LastOutcome).HasMaxLength(20);
        builder.Property(s => s.LastError).HasMaxLength(500);
        builder.HasIndex(s => new { s.Pending, s.NextAttemptAt });
    }
}
