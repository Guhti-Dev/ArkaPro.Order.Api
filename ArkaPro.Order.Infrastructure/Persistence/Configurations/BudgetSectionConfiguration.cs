using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Infrastructure.Persistence.Configurations;

public class BudgetSectionConfiguration : IEntityTypeConfiguration<BudgetSection>
{
    public void Configure(EntityTypeBuilder<BudgetSection> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Name).IsRequired().HasMaxLength(BudgetSection.NameMaxLength);
        builder.Property(s => s.SearchKey).IsRequired().HasMaxLength(BudgetSection.NameMaxLength);
        builder.Property(s => s.CreatedAt).IsRequired();

        // Um nome por empresa, ignorando acento/maiúsculas ("Sala" = "sala")
        // Também garante uma só "Geral" por empresa (o nome é reservado)
        builder.HasIndex(s => new { s.BusinessId, s.SearchKey }).IsUnique();

        // Empresa vive no ArkaPro.Business.Api: só o código, sem FK (o índice acima já cobre)
    }
}
