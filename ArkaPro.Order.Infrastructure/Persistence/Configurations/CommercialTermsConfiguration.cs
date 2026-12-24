using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Infrastructure.Persistence.Configurations;

public class CommercialTermsConfiguration : IEntityTypeConfiguration<CommercialTerms>
{
    public void Configure(EntityTypeBuilder<CommercialTerms> builder)
    {
        builder.HasKey(t => t.Id);
        builder.HasIndex(t => t.BusinessId).IsUnique();

        builder.Property(t => t.Validity).IsRequired().HasDefaultValue(10);
        builder.Property(t => t.ValidityUnit).IsRequired().HasConversion<string>().HasMaxLength(20)
               .HasDefaultValue(ValidityUnit.Days);
        builder.Property(t => t.Payment).IsRequired().HasColumnType("decimal(18,2)").HasDefaultValue(50m);
        builder.Property(t => t.PaymentType).IsRequired().HasConversion<string>().HasMaxLength(20)
               .HasDefaultValue(PaymentType.Percentage);
        builder.Property(t => t.Notes).HasMaxLength(CommercialTerms.NotesMaxLength);
        builder.Property(t => t.CreatedAt).IsRequired();

        // Empresa vive no ArkaPro.Business.Api: só o código, sem FK (o índice acima já cobre)
    }
}
