using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Infrastructure.Persistence.Configurations;

public class BudgetSettingsConfiguration : IEntityTypeConfiguration<BudgetSettings>
{
    public void Configure(EntityTypeBuilder<BudgetSettings> builder)
    {
        builder.HasKey(s => s.Id);
        builder.HasIndex(s => s.BusinessId).IsUnique();

        builder.Property(s => s.FooterText).HasMaxLength(BudgetSettings.FooterTextMaxLength);
        builder.Property(s => s.Motto).HasMaxLength(BudgetSettings.MottoMaxLength);
        builder.Property(s => s.ShowAdditionalAmount).IsRequired().HasDefaultValue(true);
        builder.Property(s => s.ShowMaterialCost).IsRequired().HasDefaultValue(true);
        builder.Property(s => s.ShowDiscount).IsRequired().HasDefaultValue(true);
        builder.Property(s => s.AllowServicePriceChange).IsRequired().HasDefaultValue(true);
        builder.Property(s => s.AllowServiceDescriptionChange).IsRequired().HasDefaultValue(true);
        builder.Property(s => s.UseSections).IsRequired().HasDefaultValue(false);
        builder.Property(s => s.SectionLabel).IsRequired().HasMaxLength(BudgetSettings.SectionLabelMaxLength)
               .HasDefaultValue(BudgetSettings.DefaultSectionLabel);
        builder.Property(s => s.CreatedAt).IsRequired();

        // Empresa vive no ArkaPro.Business.Api: só o código, sem FK (o índice acima já cobre)
    }
}
