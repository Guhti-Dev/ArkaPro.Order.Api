namespace ArkaPro.Order.Application.Services;

/// <summary>Chave no storage de cada planta/imagem enviada para análise por IA.</summary>
public static class BudgetAnalysisFileKey
{
    /// <summary>Termina num GUID: arquivo imutável (cache longo no FilesController).</summary>
    public static string Create(Guid businessId, Guid analysisId, string extension) =>
        $"Empresa-{businessId}/Analises/{analysisId}/{Guid.NewGuid():N}{extension}";
}
