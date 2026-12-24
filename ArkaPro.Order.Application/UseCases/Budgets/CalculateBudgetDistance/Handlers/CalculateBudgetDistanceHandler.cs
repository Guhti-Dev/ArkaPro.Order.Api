using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.CalculateBudgetDistance.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.CalculateBudgetDistance.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Contracts;
using ArkaPro.Order.Domain.Entity.Address;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.CalculateBudgetDistance.Handlers;

/// <summary>
/// Calcula a distância entre o endereço da empresa (origem) e o endereço de
/// serviço (destino) usando o <see cref="IDistanceCalculator"/>. Endpoint é
/// chamado pelo front conforme o usuário monta o orçamento — não persiste nada.
/// Tudo que pode dar errado vira <see cref="CalculateBudgetDistanceResult"/>
/// com <c>DistanceKm=null</c> + <c>Reason</c> explicativo.
/// </summary>
public class CalculateBudgetDistanceHandler : ICalculateBudgetDistanceHandler
{
    private readonly IClientDirectory _clients;
    private readonly IBusinessDirectory _units;
    private readonly IDistanceCalculator _calculator;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;

    public CalculateBudgetDistanceHandler(IClientDirectory clients, IBusinessDirectory units, 
        IDistanceCalculator calculator,
        ICacheService cache,
        CacheKeys keys)
    {
        _clients = clients;
        _units = units;
        _calculator        = calculator;
        _cache             = cache;
        _keys              = keys;
    }

    /// <summary>Endereço do cliente já formatado; Found=false quando o cliente não é da empresa.</summary>
    private sealed record ClientAddress(bool Found, string? Text);

    public async Task<CalculateBudgetDistanceResult> HandleAsync(
        CalculateBudgetDistanceCommand command,
        CancellationToken cancellationToken = default)
    {
        // Unidade → empresa: o repositório já responde do cache
        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            command.OperationalUnitId, command.BusinessId, cancellationToken);
        if (!ouBelongsToBusiness)
            throw new NotFoundException("Unidade operacional não encontrada.");

        // Origem = endereço primário da empresa (muda junto com o perfil → área Branding)
        var originKey = await _keys.ForBusinessAsync(command.BusinessId, "origin-address", null, cancellationToken, CacheArea.Branding);
        var originText = await _cache.GetOrSetAsync(originKey, async ct =>
        {
            var profile = await _units.GetCardAsync(command.BusinessId, ct);
            return profile?.Address is { } addr ? FormatAddress(addr.ToEntity()) : null;
        }, CacheTtl.Reference, cancellationToken);
        if (originText is null)
            return new CalculateBudgetDistanceResult(null, null,
                "Cadastre o endereço da empresa no perfil para calcular a distância.");

        // Destino = endereço do cliente (área Clients) OU endereço informado no formulário.
        string destinationText;
        if (command.ServiceAtClientAddress)
        {
            var clientKey = await _keys.ForBusinessAsync(command.BusinessId, "client-address", new { command.ClientId }, cancellationToken, CacheArea.Clients);
            var client = await _cache.GetOrSetAsync(clientKey, async ct =>
            {
                var c = await _clients.GetByIdAsync(command.ClientId, ct);
                if (c is null || c.BusinessId != command.BusinessId) return new ClientAddress(false, null);
                return new ClientAddress(true, c.Address is null ? null : FormatAddress(c.Address.ToEntity()));
            }, CacheTtl.Reference, cancellationToken);

            if (!client.Found)
                return new CalculateBudgetDistanceResult(null, null, "Cliente não encontrado.");
            if (client.Text is null)
                return new CalculateBudgetDistanceResult(null, null, "Cliente sem endereço cadastrado.");
            destinationText = client.Text;
        }
        else
        {
            // Endereço custom — usa direto da entrada do form sem persistir.
            var addr = command.ServiceAddress;
            if (addr is null || string.IsNullOrWhiteSpace(addr.PublicPlace) || string.IsNullOrWhiteSpace(addr.City))
                return new CalculateBudgetDistanceResult(null, null,
                    "Preencha pelo menos logradouro e cidade do endereço de serviço.");
            destinationText = FormatAddress(Address.Create(
                addr.PostalCode ?? string.Empty, addr.PublicPlace ?? string.Empty,
                addr.Number ?? string.Empty, addr.City ?? string.Empty,
                addr.State ?? string.Empty, addr.Country ?? "Brasil",
                addr.Complement, addr.Neighborhood));
        }

        var result = await _calculator.CalculateAsync(originText, destinationText, cancellationToken);
        if (result is null)
            return new CalculateBudgetDistanceResult(null, null,
                "Não foi possível calcular a distância no momento.");

        return new CalculateBudgetDistanceResult(result.DistanceKm, result.DurationMinutes, null);
    }

    /// <summary>
    /// Monta uma string de endereço em formato amigável para o Google geocoder.
    /// CEP + cidade + UF + país é o que mais ajuda na ambiguidade — logradouro
    /// e número sem isso podem cair em ruas homônimas em outra cidade.
    /// </summary>
    private static string FormatAddress(Address addr)
    {
        var parts = new List<string>();
        var streetLine = string.Join(", ", new[] { addr.PublicPlace, addr.Number }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
        if (!string.IsNullOrWhiteSpace(streetLine)) parts.Add(streetLine);
        if (!string.IsNullOrWhiteSpace(addr.Neighborhood)) parts.Add(addr.Neighborhood!);
        if (!string.IsNullOrWhiteSpace(addr.City))         parts.Add(addr.City!);
        if (!string.IsNullOrWhiteSpace(addr.State))        parts.Add(addr.State!);
        if (!string.IsNullOrWhiteSpace(addr.PostalCode))   parts.Add(addr.PostalCode!);
        if (!string.IsNullOrWhiteSpace(addr.Country))      parts.Add(addr.Country!);
        return string.Join(", ", parts);
    }
}
