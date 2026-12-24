using Microsoft.Extensions.Options;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Infrastructure.Settings;

namespace ArkaPro.Order.Infrastructure.Peers;

/// <summary>
/// ArkaPro.Business.Api: unidade → empresa, dados da empresa e equipe da unidade. O cache é o
/// mesmo Redis dos outros serviços: unidade → empresa nunca muda, e os dados da empresa ficam
/// na área Branding (o Business invalida quando o perfil muda).
/// </summary>
public sealed class BusinessDirectoryClient : PeerClient, IBusinessDirectory
{
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    protected override string Service => "Business";

    public BusinessDirectoryClient(HttpClient http, IOptionsMonitor<PeerSettings> settings, ICacheService cache, CacheKeys keys)
        : base(http, settings.Get("Business"))
    {
        _cache = cache;
        _keys  = keys;
    }

    public async Task<bool> OperationalUnitBelongsToBusinessAsync(Guid operationalUnitId, Guid businessId, CancellationToken cancellationToken = default) =>
        await GetBusinessIdByOperationalUnitAsync(operationalUnitId, cancellationToken) == businessId;

    public Task<Guid?> GetBusinessIdByOperationalUnitAsync(Guid operationalUnitId, CancellationToken cancellationToken = default) =>
        // Unidade inexistente não entra no cache (id aleatório não ocupa espaço)
        _cache.GetOrSetAsync(
            CacheKeys.OperationalUnitBusiness(operationalUnitId),
            async ct => (await FetchUnitAsync(operationalUnitId, ct))?.BusinessId,
            CacheTtl.Ownership,
            businessId => businessId is not null,
            cancellationToken);

    public async Task<UnitInfo?> GetUnitAsync(Guid operationalUnitId, CancellationToken cancellationToken = default)
    {
        var businessId = await GetBusinessIdByOperationalUnitAsync(operationalUnitId, cancellationToken);
        if (businessId is not { } b) return null;
        var key = await _keys.ForBusinessAsync(b, "unit-info", new { operationalUnitId }, cancellationToken, CacheArea.Branding);
        return await _cache.GetOrSetAsync(key, ct => FetchUnitAsync(operationalUnitId, ct), CacheTtl.Reference, u => u is not null, cancellationToken);
    }

    public async Task<BusinessCard?> GetCardAsync(Guid businessId, CancellationToken cancellationToken = default)
    {
        if (businessId == Guid.Empty) return null;
        var key = await _keys.ForBusinessAsync(businessId, "business-card", null, cancellationToken, CacheArea.Branding);
        return await _cache.GetOrSetAsync(key,
            ct => SendAsync<BusinessCard>(HttpMethod.Get, $"internal/businesses/{businessId}/card", null, ct, notFoundAsNull: true),
            CacheTtl.Reference, c => c is not null, cancellationToken);
    }

    public async Task<List<Guid>> GetStaffUserIdsAsync(Guid operationalUnitId, CancellationToken cancellationToken = default) =>
        await SendAsync<List<Guid>>(HttpMethod.Get, $"internal/units/{operationalUnitId}/user-ids", null, cancellationToken) ?? [];

    private Task<UnitInfo?> FetchUnitAsync(Guid operationalUnitId, CancellationToken ct) =>
        SendAsync<UnitInfo>(HttpMethod.Get, $"internal/units/{operationalUnitId}", null, ct, notFoundAsNull: true);
}

/// <summary>ArkaPro.Customer.Api: clientes do orçamento (dados atuais, sem cache aqui) e usuários.</summary>
public sealed class ClientDirectoryClient : PeerClient, IClientDirectory
{
    protected override string Service => "Customer";

    public ClientDirectoryClient(HttpClient http, IOptionsMonitor<PeerSettings> settings)
        : base(http, settings.Get("Customer")) { }

    public Task<ClientCard?> GetByIdAsync(Guid clientId, CancellationToken cancellationToken = default) =>
        SendAsync<ClientCard>(HttpMethod.Get, $"internal/clients/{clientId}", null, cancellationToken, notFoundAsNull: true);

    public async Task<Dictionary<Guid, string>> GetNamesByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0) return [];
        var names = await SendAsync<List<ClientName>>(HttpMethod.Post, "internal/clients/names", new { ids = list }, cancellationToken) ?? [];
        return names.ToDictionary(n => n.Id, n => n.Name);
    }

    public async Task<List<Guid>> SearchIdsAsync(Guid businessId, string term, CancellationToken cancellationToken = default) =>
        string.IsNullOrWhiteSpace(term)
            ? []
            : await SendAsync<List<Guid>>(HttpMethod.Get,
                  $"internal/businesses/{businessId}/clients/search?q={Uri.EscapeDataString(term.Trim())}", null, cancellationToken) ?? [];

    public async Task<List<Guid>> FilterActiveUsersAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default)
    {
        var list = userIds.Distinct().ToList();
        if (list.Count == 0) return [];
        return await SendAsync<List<Guid>>(HttpMethod.Post, "internal/users/active", list, cancellationToken) ?? [];
    }

    private sealed record ClientName(Guid Id, string Name);
}
