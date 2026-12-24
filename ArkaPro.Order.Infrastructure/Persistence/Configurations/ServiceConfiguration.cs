using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Order.Domain.Entity.Service;

namespace ArkaPro.Order.Infrastructure.Persistence.Configurations;

public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Name).IsRequired().HasMaxLength(200);
        builder.Property(s => s.Description).HasMaxLength(10000);   // HTML do editor de texto
        builder.Property(s => s.Price).IsRequired().HasColumnType("decimal(18,2)");
        builder.Property(s => s.Status).IsRequired().HasConversion<string>().HasMaxLength(50);
        builder.Property(s => s.ImageUrl).HasMaxLength(1000);
        builder.Property(s => s.CreatedAt).IsRequired();

        // Unidade vive no ArkaPro.Business.Api: só o código, sem FK
        builder.HasIndex(s => s.OperationalUnitId);

        builder.HasOne(s => s.Category)
               .WithMany(c => c.Services)
               .HasForeignKey(s => s.CategoryId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.UnitOfMeasure)
               .WithMany()
               .HasForeignKey(s => s.UnitOfMeasureId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
