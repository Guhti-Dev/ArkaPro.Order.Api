using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Infrastructure.Persistence.Configurations;

public class BudgetItemConfiguration : IEntityTypeConfiguration<BudgetItem>
{
    public void Configure(EntityTypeBuilder<BudgetItem> builder)
    {
        builder.HasKey(i => i.Id);
        builder.Property(i => i.ServiceNameSnapshot).IsRequired().HasMaxLength(200);
        builder.Property(i => i.UnitOfMeasureSymbol).IsRequired().HasMaxLength(20).HasDefaultValue("un");
        builder.Property(i => i.UnitPrice).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(i => i.Quantity).IsRequired().HasColumnType("decimal(18,4)");
        builder.Property(i => i.TotalPrice).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(i => i.DiscountAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(i => i.AdditionalAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(i => i.FinalPrice).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(i => i.Description).HasMaxLength(10000);   // HTML do editor de texto
        builder.Property(i => i.SortOrder).IsRequired().HasDefaultValue(0);
        builder.Property(i => i.SectionName).HasMaxLength(BudgetSection.NameMaxLength);

        // Excluir a divisão não mexe no orçamento: o item fica com o nome gravado (SectionName)
        builder.HasOne<BudgetSection>()
               .WithMany()
               .HasForeignKey(i => i.SectionId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(i => i.Materials)
               .WithOne()
               .HasForeignKey(m => m.BudgetItemId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
