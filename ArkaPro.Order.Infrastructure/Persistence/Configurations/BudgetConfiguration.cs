using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Infrastructure.Persistence.Configurations;

public class BudgetConfiguration : IEntityTypeConfiguration<Budget>
{
    public void Configure(EntityTypeBuilder<Budget> builder)
    {
        builder.HasKey(b => b.Id);
        builder.Property(b => b.PublicId).IsRequired();
        builder.Property(b => b.Number).IsRequired().HasMaxLength(20);
        builder.Property(b => b.Status).IsRequired().HasConversion<string>().HasMaxLength(50);
        builder.Property(b => b.IssueDate).IsRequired();
        builder.Property(b => b.ValidUntil).IsRequired();
        builder.Property(b => b.OpenedAt).IsRequired();
        // Dashboard: abertos e decididos no mês, por unidade
        builder.HasIndex(b => new { b.OperationalUnitId, b.OpenedAt });
        builder.HasIndex(b => new { b.OperationalUnitId, b.DecisionDate });
        builder.Property(b => b.SubTotal).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(b => b.DiscountAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(b => b.AdditionalAmount).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(b => b.Total).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(b => b.TotalMaterialCost).HasColumnType("decimal(18,2)");
        builder.Property(b => b.MaterialCostPassedThrough).IsRequired();
        builder.Property(b => b.Profit).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(b => b.ShowAdditionalAmount).IsRequired();
        builder.Property(b => b.ShowMaterialValues).IsRequired();
        builder.Property(b => b.Description).HasMaxLength(10000);   // HTML do editor de texto
        builder.Property(b => b.ValidityUnit).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.Payment).HasColumnType("decimal(18,2)");
        builder.Property(b => b.PaymentType).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.AdditionalPercent).HasColumnType("decimal(9,2)");
        builder.Property(b => b.FooterText).HasMaxLength(BudgetSettings.FooterTextMaxLength);
        builder.Property(b => b.SectionLabel).HasMaxLength(BudgetSettings.SectionLabelMaxLength);
        builder.Property(b => b.BusinessSnapshot).HasColumnType("jsonb");
        builder.Property(b => b.ClientSnapshot).HasColumnType("jsonb");
        builder.Property(b => b.CreatedAt).IsRequired();
        builder.Property(b => b.EnableLinkApproval).IsRequired();
        builder.Property(b => b.SecureCode).HasMaxLength(7);
        builder.Property(b => b.ServiceAtClientAddress).IsRequired();
        builder.Property(b => b.ServiceDistanceKm).HasColumnType("decimal(10,2)");

        // Unidade vive no ArkaPro.Business.Api: só o código, sem FK

        builder.HasMany(b => b.Items)
               .WithOne()
               .HasForeignKey(i => i.BudgetId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(b => b.ServiceAddresses)
               .WithOne()
               .HasForeignKey(ba => ba.BudgetId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
