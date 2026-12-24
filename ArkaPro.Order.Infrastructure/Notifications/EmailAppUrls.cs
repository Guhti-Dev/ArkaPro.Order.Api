using Microsoft.Extensions.Configuration;
using ArkaPro.Order.Application.Interfaces;

namespace ArkaPro.Order.Infrastructure.Notifications;

/// <summary>
/// Lê App:PublicUrl. Aceita ainda o antigo Resend:PublicAppUrl, para o deploy não
/// depender de trocar a variável no mesmo momento.
/// </summary>
public class EmailAppUrls : IEmailAppUrls
{
    private const string Default = "https://app.arkapro.com.br";

    public EmailAppUrls(IConfiguration configuration)
    {
        var url = configuration["App:PublicUrl"];
        if (string.IsNullOrWhiteSpace(url)) url = configuration["Resend:PublicAppUrl"];
        PublicAppUrl = string.IsNullOrWhiteSpace(url) ? Default : url.TrimEnd('/');
    }

    public string PublicAppUrl { get; }
}
