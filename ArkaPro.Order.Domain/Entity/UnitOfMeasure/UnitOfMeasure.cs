namespace ArkaPro.Order.Domain.Entity.UnitOfMeasure;

public class UnitOfMeasure
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Symbol { get; private set; } = string.Empty;

    private UnitOfMeasure() { }

    public static UnitOfMeasure Create(string name, string symbol) => new()
    {
        Id = Guid.NewGuid(),
        Name = name.Trim(),
        Symbol = symbol.Trim()
    };
}
