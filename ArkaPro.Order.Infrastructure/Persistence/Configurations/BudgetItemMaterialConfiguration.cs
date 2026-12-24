using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Infrastructure.Persistence.Configurations;

public class BudgetItemMaterialConfiguration : IEntityTypeConfiguration<BudgetItemMaterial>
{
    public void Configure(EntityTypeBuilder<BudgetItemMaterial> builder)
    {
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Name).IsRequired().HasMaxLength(300);
        builder.Property(m => m.UnitPrice).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(m => m.Quantity).IsRequired().HasColumnType("decimal(18,4)");
        builder.Property(m => m.TotalPrice).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(m => m.MaterialSourceType).IsRequired().HasConversion<string>().HasMaxLength(50);
    }
}
