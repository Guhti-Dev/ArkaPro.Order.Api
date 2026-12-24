namespace ArkaPro.Order.Infrastructure.Settings;

public class GoogleMapsSettings
{
    /// <summary>Chave com a "Routes API" ativada e liberada nas restrições da chave.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Base da Routes API (Compute Route Matrix).</summary>
    public string RoutesBaseUrl { get; set; } = "https://routes.googleapis.com";

    /// <summary>
    /// Base da API legada (Distance Matrix). Não é mais usada: o Google não permite
    /// ativar a Distance Matrix (Legacy) em projetos novos. Mantida só para não
    /// quebrar configurações existentes.
    /// </summary>
    public string BaseUrl { get; set; } = "https://maps.googleapis.com";
}
