using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Domain.Entity.Category;

public class Category
{
    public Guid Id { get; private set; }
    /// <summary>Unidade (ArkaPro.Business.Api). Referência externa, sem FK.</summary>
    public Guid OperationalUnitId { get; private set; }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? Color { get; private set; }
    public CategoryStatus Status { get; private set; } = CategoryStatus.Active;

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    public List<Service.Service> Services { get; private set; } = new();

    private Category() { }

    public static Category Create(Guid operationalUnitId, string name, string? description, string? color)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome da categoria é obrigatório.");

        return new Category
        {
            Id = Guid.NewGuid(),
            OperationalUnitId = operationalUnitId,
            Name = name.Trim(),
            Description = description?.Trim(),
            Color = color?.Trim(),
            Status = CategoryStatus.Active,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Update(string name, string? description, string? color)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome da categoria é obrigatório.");

        Name = name.Trim();
        Description = description?.Trim();
        Color = color?.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        Status = CategoryStatus.Inactive;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        Status = CategoryStatus.Active;
        UpdatedAt = DateTime.UtcNow;
    }
}
