using ArkaPro.Order.Domain.Entity.Address;

namespace ArkaPro.Order.Application.Interfaces;

/// <summary>Endereço vindo de outro serviço (cliente no Customer, empresa no Business).</summary>
public sealed record PeerAddress(
    string? PostalCode, string? PublicPlace, string? Number, string? Complement, string? Neighborhood,
    string? City, string? State, string? Country)
{
    /// <summary>Cópia local (snapshot) para o orçamento ou para o cálculo de distância.</summary>
    public Address ToEntity() => Address.Create(
        PostalCode ?? string.Empty, PublicPlace ?? string.Empty, Number ?? string.Empty,
        City ?? string.Empty, State ?? string.Empty, Country ?? "Brasil", Complement, Neighborhood);
}

/// <summary>Cliente (ArkaPro.Customer.Api): nome, contatos, documento principal e primeiro endereço.</summary>
public sealed record ClientCard(
    Guid Id,
    Guid BusinessId,
    string Name,
    bool IsActive,
    string? Phone,
    string? Email,
    string? Document,
    string? DocumentType,
    PeerAddress? Address,
    List<Guid> OperationalUnitIds);

/// <summary>Unidade e a empresa dona (ArkaPro.Business.Api).</summary>
public sealed record UnitInfo(Guid OperationalUnitId, Guid BusinessId, string BusinessName, string BusinessType, string? City, string? State);

/// <summary>Dados cadastrais da empresa (ArkaPro.Business.Api).</summary>
public sealed record BusinessCard(
    Guid BusinessId,
    string Name,
    string BusinessType,
    string? TaxRegime,
    string? LogoKey,
    string? DocumentNumber,
    string? DocumentType,
    string? Phone,
    string? Email,
    PeerAddress? Address);

/// <summary>Clientes e usuários no ArkaPro.Customer.Api.</summary>
public interface IClientDirectory
{
    Task<ClientCard?> GetByIdAsync(Guid clientId, CancellationToken cancellationToken = default);

    /// <summary>Nome de cada cliente (os que não existem ficam de fora).</summary>
    Task<Dictionary<Guid, string>> GetNamesByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>Clientes da empresa cujo nome contém o termo (busca da lista de orçamentos).</summary>
    Task<List<Guid>> SearchIdsAsync(Guid businessId, string term, CancellationToken cancellationToken = default);

    /// <summary>Dos usuários informados, os ativos.</summary>
    Task<List<Guid>> FilterActiveUsersAsync(IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);
}

/// <summary>Empresa, unidades e equipe no ArkaPro.Business.Api.</summary>
public interface IBusinessDirectory
{
    Task<bool> OperationalUnitBelongsToBusinessAsync(Guid operationalUnitId, Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Empresa dona da unidade (em cache: nunca muda); null se a unidade não existe.</summary>
    Task<Guid?> GetBusinessIdByOperationalUnitAsync(Guid operationalUnitId, CancellationToken cancellationToken = default);

    Task<UnitInfo?> GetUnitAsync(Guid operationalUnitId, CancellationToken cancellationToken = default);

    Task<BusinessCard?> GetCardAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Usuários dos colaboradores ativos da unidade.</summary>
    Task<List<Guid>> GetStaffUserIdsAsync(Guid operationalUnitId, CancellationToken cancellationToken = default);
}
