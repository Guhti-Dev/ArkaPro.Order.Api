namespace ArkaPro.Order.Application.Services;

/// <summary>
/// Chave da imagem do serviço no storage. O valor gravado em <c>Service.ImageUrl</c>
/// é a KEY (não uma URL); a URL de leitura é montada sob demanda pelo <c>IStorageService</c>.
/// </summary>
public static class ServiceImageKey
{
    /// <summary>Chave única por upload: cada imagem nova tem uma URL nova, sem cache velho.</summary>
    public static string Create(Guid businessId, Guid serviceId, string extension) =>
        $"Empresa-{businessId}/Servicos/{serviceId}/{Guid.NewGuid():N}{extension}";
}
