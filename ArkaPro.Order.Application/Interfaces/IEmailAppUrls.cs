namespace ArkaPro.Order.Application.Interfaces;

/// <summary>
/// Endereço público do app (SPA), para montar os links dos e-mails (aprovação,
/// redefinição de senha). Configurado em App:PublicUrl.
/// </summary>
public interface IEmailAppUrls
{
    string PublicAppUrl { get; }
}
