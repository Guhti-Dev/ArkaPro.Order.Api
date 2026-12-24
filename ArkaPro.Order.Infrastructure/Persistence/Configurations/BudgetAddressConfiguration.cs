using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ArkaPro.Order.Domain.Entity.Address;

namespace ArkaPro.Order.Infrastructure.Persistence.Configurations;

public class BudgetAddressConfiguration : IEntityTypeConfiguration<BudgetAddress>
{
    public void Configure(EntityTypeBuilder<BudgetAddress> builder)
    {
        builder.HasKey(ba => new { ba.BudgetId, ba.AddressId });
        builder.Property(ba => ba.CreatedAt).IsRequired();

        // Address: snapshot independente — quando o BudgetAddress sai (orçamento
        // deletado/superseded em cascade), o Address órfão precisa ser limpo.
        // Cascade aqui significa: deletar a junction também deleta o Address
        // (porque sabemos que ele é exclusivo do orçamento).
        builder.HasOne(ba => ba.Address)
               .WithMany()
               .HasForeignKey(ba => ba.AddressId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
