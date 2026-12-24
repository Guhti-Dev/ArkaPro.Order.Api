using System.Text.Json;

namespace ArkaPro.Order.Application.UseCases.BudgetAnalyses.Common;

/// <summary>
/// Sugestão de orçamento montada a partir da leitura da IA, já com os preços do catálogo.
/// Gravada como JSON na análise; o front usa para preencher o novo orçamento.
/// </summary>
public sealed record BudgetAnalysisSuggestion(
    string Summary,
    bool UseSections,
    List<SuggestedRoom> Rooms,
    List<SuggestedItem> Items,
    List<string> Warnings,
    double? DeclaredTotalArea,
    double RoomsArea,
    bool AreaMismatch,
    decimal LaborTotal)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

public sealed record SuggestedRoom(
    string Name, string Type, double? FloorArea, double? Perimeter, double? CeilingHeight, double? WallArea,
    string Confidence, string? Source);

/// <param name="Room">Ambiente do item (null = geral / sem divisão).</param>
/// <param name="InCatalog">false = a IA sugeriu um serviço que não está cadastrado.</param>
public sealed record SuggestedItem(
    string? Room,
    Guid? ServiceId,
    string ServiceName,
    string Unit,
    decimal Quantity,
    decimal UnitPrice,
    decimal Total,
    string Basis,
    string Confidence,
    bool InCatalog,
    List<SuggestedMaterial> Materials);

/// <summary>Material só com quantidade: o preço o usuário completa no orçamento.</summary>
public sealed record SuggestedMaterial(string Name, decimal Quantity, string Unit, string? Note);
