using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Domain.Entity.Budget;

public class BudgetItemMaterial
{
    public Guid Id { get; private set; }
    public Guid BudgetItemId { get; internal set; }
    public Guid? MaterialId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal TotalPrice { get; private set; }
    public MaterialSourceType MaterialSourceType { get; private set; }

    private BudgetItemMaterial() { }

    public static BudgetItemMaterial Create(
        Guid? materialId,
        string name,
        decimal unitPrice,
        decimal quantity,
        MaterialSourceType sourceType)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do material é obrigatório.");

        if (quantity <= 0)
            throw new DomainException("A quantidade do material deve ser maior que zero.");

        if (unitPrice < 0)
            throw new DomainException("O preço do material não pode ser negativo.");

        return new BudgetItemMaterial
        {
            Id = Guid.NewGuid(),
            MaterialId = materialId,
            Name = name.Trim(),
            UnitPrice = unitPrice,
            Quantity = quantity,
            TotalPrice = Math.Round(unitPrice * quantity, 2),
            MaterialSourceType = sourceType
        };
    }
}
