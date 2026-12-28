using ArkaPro.Order.Infrastructure.Caching;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Domain.Interfaces;
using ArkaPro.Order.Infrastructure.Manager;
using ArkaPro.Order.Infrastructure.Maps;
using ArkaPro.Order.Infrastructure.Notifications;
using ArkaPro.Order.Infrastructure.Persistence;
using ArkaPro.Order.Infrastructure.Repositories;
using ArkaPro.Order.Infrastructure.Internal;
using ArkaPro.Order.Infrastructure.Peers;
using ArkaPro.Order.Infrastructure.Persistence.Import;
using ArkaPro.Order.Infrastructure.Financial;
using ArkaPro.Order.Infrastructure.Settings;
using ArkaPro.Order.Infrastructure.Storage;


namespace ArkaPro.Order.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionString 'DefaultConnection' não configurada.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));
        services.AddScoped<MainDatabaseImporter>();
        services.AddScoped<OrderPurge>();
        services.AddScoped<FinancialImport>();

        services.Configure<CloudflareR2Settings>(configuration.GetSection("CloudflareR2"));
        services.AddSingleton<IStorageService, CloudflareR2StorageService>();

        // Cache (Redis). Desligado ou sem connection string → NoOp: leituras vão direto ao banco.
        services.Configure<RedisSettings>(configuration.GetSection("Redis"));
        var redis = configuration.GetSection("Redis").Get<RedisSettings>() ?? new RedisSettings();
        if (redis.Enabled && !string.IsNullOrWhiteSpace(redis.ConnectionString))
            services.AddSingleton<RedisCacheService>();
        else
            services.AddSingleton<NoOpCacheService>();
        services.AddSingleton<ICacheService>(sp => (ICacheService?)sp.GetService<RedisCacheService>() ?? sp.GetRequiredService<NoOpCacheService>());
        services.AddSingleton<ICacheHealth>(sp => (ICacheHealth)sp.GetRequiredService<ICacheService>());

        // E-mails: saem pela arkapro-notification-api (templates, fila e reenvio ficam lá).
        // Timeout acima dos 15 s que ela espera pelo provedor no envio com espera.
        services.Configure<NotificationSettings>(configuration.GetSection("Notification"));
        var notification = configuration.GetSection("Notification").Get<NotificationSettings>() ?? new NotificationSettings();
        services.AddHttpClient<INotificationClient, NotificationApiClient>(http =>
        {
            if (!string.IsNullOrWhiteSpace(notification.BaseUrl))
                http.BaseAddress = new Uri(notification.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(20);
        });
        services.AddScoped<IBudgetSecureCodeNotifier, BudgetSecureCodeNotifier>();
        services.AddScoped<IBudgetResponseNotifier, BudgetResponseNotifier>();

        services.AddSingleton<IEmailAppUrls, EmailAppUrls>();

        // Recursos liga/desliga do painel de gerenciamento (rede interna; fail-open)
        services.Configure<ManagerSettings>(configuration.GetSection("Manager"));
        var manager = configuration.GetSection("Manager").Get<ManagerSettings>() ?? new ManagerSettings();
        services.AddHttpClient<IFeatureGate, ManagerFeatureGate>(http =>
        {
            if (!string.IsNullOrWhiteSpace(manager.BaseUrl))
                http.BaseAddress = new Uri(manager.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(3);   // checagem rápida: na dúvida, libera
        });
        // Assinatura obrigatória e pagamento do plano (rotas internas do painel). Checagens de acesso
        // usam 5 s por requisição; gerar/confirmar pagamento espera o gateway (até 40 s)
        services.AddHttpClient<ISubscriptionGate, ManagerSubscriptionGate>(http =>
        {
            if (!string.IsNullOrWhiteSpace(manager.BaseUrl))
                http.BaseAddress = new Uri(manager.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(40);
        });

        // IA (arkapro-ia-api, rede interna): análises e consumo ficam lá, no banco ARKAPRO_IA.
        // Timeout cobre só as chamadas rápidas (a análise roda em segundo plano na IA)
        services.Configure<ArkaPro.Order.Infrastructure.Ai.IaSettings>(configuration.GetSection("Ia"));
        var ia = configuration.GetSection("Ia").Get<ArkaPro.Order.Infrastructure.Ai.IaSettings>() ?? new ArkaPro.Order.Infrastructure.Ai.IaSettings();
        services.AddHttpClient<IAiGateway, ArkaPro.Order.Infrastructure.Ai.AiApiClient>(http =>
        {
            if (!string.IsNullOrWhiteSpace(ia.BaseUrl))
                http.BaseAddress = new Uri(ia.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(20);
        });
        services.AddSingleton<IManagerLinkStatus, ManagerLinkStatus>();

        // Google Maps Distance Matrix — HttpClient tipado, conexão reaproveitada
        // entre cálculos. Falhas viram null no caller, não exceção.
        services.Configure<GoogleMapsSettings>(configuration.GetSection("GoogleMaps"));
        services.AddHttpClient<GoogleDistanceCalculator>();
        // Mesmo par de endereços não volta ao Google (pago) enquanto estiver em cache
        services.AddScoped<IDistanceCalculator, CachingDistanceCalculator>();

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<IUnitOfMeasureRepository, UnitOfMeasureRepository>();
        services.AddScoped<IBudgetRepository, BudgetRepository>();
        services.AddScoped<IBudgetSettingsRepository, BudgetSettingsRepository>();
        services.AddScoped<IBudgetSectionRepository, BudgetSectionRepository>();

        // Financeiro (ArkaPro.Financial.Api): orçamentos aprovados vão por fila (FINANCEIRO_SINCRONIZACAO)
        services.Configure<FinancialSettings>(configuration.GetSection("Financial"));
        var financial = configuration.GetSection("Financial").Get<FinancialSettings>() ?? new FinancialSettings();
        services.AddHttpClient<FinancialClient>(http =>
        {
            if (!string.IsNullOrWhiteSpace(financial.BaseUrl))
                http.BaseAddress = new Uri(financial.BaseUrl.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddTransient<IFinancialClient>(sp => sp.GetRequiredService<FinancialClient>());

        // Outros serviços do domínio: Business (empresa, unidades, equipe) e Customer (clientes, usuários)
        services.Configure<PeerSettings>("Business", configuration.GetSection("Business"));
        services.Configure<PeerSettings>("Customer", configuration.GetSection("Customer"));
        services.AddHttpClient<IBusinessDirectory, BusinessDirectoryClient>(http =>
        {
            var url = configuration["Business:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(url)) http.BaseAddress = new Uri(url.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddHttpClient<IClientDirectory, ClientDirectoryClient>(http =>
        {
            var url = configuration["Customer:BaseUrl"];
            if (!string.IsNullOrWhiteSpace(url)) http.BaseAddress = new Uri(url.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(15);
        });

        return services;
    }
}
