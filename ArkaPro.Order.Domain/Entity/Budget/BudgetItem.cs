using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Domain.Entity.Budget;

public class BudgetItem
{
    public Guid Id { get; private set; }
    public Guid BudgetId { get; internal set; }
    public Guid ServiceId { get; private set; }
    public string ServiceNameSnapshot { get; private set; } = string.Empty;
    public string UnitOfMeasureSymbol { get; private set; } = "un";
    public decimal UnitPrice { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal TotalPrice { get; private set; }
    public decimal DiscountAmount { get; private set; }
    public decimal AdditionalAmount { get; private set; }
    public decimal FinalPrice { get; private set; }
    public string? Description { get; private set; }
    public int SortOrder { get; private set; }

    /// <summary>Divisão do orçamento (ambiente, seção…). Null = orçamento sem divisões ou divisão excluída.</summary>
    public Guid? SectionId { get; private set; }

    /// <summary>Nome da divisão como estava ao salvar (snapshot) — é o que o cliente vê.</summary>
    public string? SectionName { get; private set; }

    public List<BudgetItemMaterial> Materials { get; private set; } = new();

    private BudgetItem() { }

    public static BudgetItem Create(
        Guid serviceId,
        string serviceNameSnapshot,
        string unitOfMeasureSymbol,
        decimal unitPrice,
        decimal quantity,
        decimal discountAmount,
        decimal additionalAmount,
        string? description,
        List<BudgetItemMaterial> materials,
        int sortOrder = 0,
        Guid? sectionId = null,
        string? sectionName = null)
    {
        if (quantity <= 0)
            throw new DomainException("A quantidade deve ser maior que zero.");

        if (unitPrice < 0)
            throw new DomainException("O preço unitário não pode ser negativo.");

        var totalPrice = Math.Round(unitPrice * quantity, 2);
        var finalPrice = Math.Round(Math.Max(0, totalPrice - discountAmount + additionalAmount), 2);

        var item = new BudgetItem
        {
            Id = Guid.NewGuid(),
            ServiceId = serviceId,
            ServiceNameSnapshot = serviceNameSnapshot.Trim(),
            UnitOfMeasureSymbol = string.IsNullOrWhiteSpace(unitOfMeasureSymbol) ? "un" : unitOfMeasureSymbol.Trim(),
            UnitPrice = unitPrice,
            Quantity = quantity,
            TotalPrice = totalPrice,
            DiscountAmount = discountAmount,
            AdditionalAmount = additionalAmount,
            FinalPrice = finalPrice,
            Description = description?.Trim(),
            Materials = materials,
            SortOrder = sortOrder,
            SectionId = sectionId,
            SectionName = string.IsNullOrWhiteSpace(sectionName) ? null : sectionName.Trim(),
        };

        foreach (var m in materials)
            m.BudgetItemId = item.Id;

        return item;
    }

    public void ClearMaterials()
    {
        foreach (var m in Materials.ToList())
            Materials.Remove(m);
    }
}
