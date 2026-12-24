using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Domain.Entity.Service;

public class Service
{
    public Guid Id { get; private set; }
    /// <summary>Unidade (ArkaPro.Business.Api). Referência externa, sem FK.</summary>
    public Guid OperationalUnitId { get; private set; }
    public Guid? CategoryId { get; private set; }
    public Category.Category? Category { get; private set; }
    public Guid UnitOfMeasureId { get; private set; }
    public UnitOfMeasure.UnitOfMeasure? UnitOfMeasure { get; private set; }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public decimal Price { get; private set; }
    public int? EstimatedDuration { get; private set; }
    public ServiceStatus Status { get; private set; }

    /// <summary>
    /// Ilustração do serviço (opcional), exibida nos orçamentos. Guarda a KEY do
    /// storage, não uma URL — a URL é montada na leitura pelo <c>IStorageService</c>.
    /// </summary>
    public string? ImageUrl { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public Guid? CreatedByStaffId { get; private set; }
    public Guid? UpdatedByStaffId { get; private set; }

    private Service() { }

    public static Service Create(
        Guid operationalUnitId,
        Guid? categoryId,
        Guid unitOfMeasureId,
        string name,
        string? description,
        decimal price,
        int? estimatedDuration,
        Guid? createdByStaffId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do serviço é obrigatório.");

        if (price < 0)
            throw new DomainException("O preço não pode ser negativo.");

        return new Service
        {
            Id = Guid.NewGuid(),
            OperationalUnitId = operationalUnitId,
            CategoryId = categoryId,
            UnitOfMeasureId = unitOfMeasureId,
            Name = name.Trim(),
            Description = description?.Trim(),
            Price = price,
            EstimatedDuration = estimatedDuration,
            Status = ServiceStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedByStaffId = createdByStaffId
        };
    }

    public void Update(
        string name,
        string? description,
        decimal price,
        int? estimatedDuration,
        Guid? categoryId,
        Guid unitOfMeasureId,
        Guid? updatedByStaffId = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome do serviço é obrigatório.");

        if (price < 0)
            throw new DomainException("O preço não pode ser negativo.");

        Name = name.Trim();
        Description = description?.Trim();
        Price = price;
        EstimatedDuration = estimatedDuration;
        CategoryId = categoryId;
        UnitOfMeasureId = unitOfMeasureId;
        UpdatedAt = DateTime.UtcNow;
        UpdatedByStaffId = updatedByStaffId;
    }

    /// <summary>Define (key do storage) ou remove (null) a imagem do serviço.</summary>
    public void SetImage(string? storageKey)
    {
        ImageUrl  = string.IsNullOrWhiteSpace(storageKey) ? null : storageKey;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        Status = ServiceStatus.Inactive;
        UpdatedAt = DateTime.UtcNow;
    }
}
