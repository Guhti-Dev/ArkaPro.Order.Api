using ArkaPro.Order.Application.Interfaces;
using System.Text.Json;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Contracts;

namespace ArkaPro.Order.Application.Services;

/// <summary>
/// Dados de empresa e cliente como aparecem no orçamento. Usado para congelar
/// esses dados na criação (JSON em Budget.BusinessSnapshot/ClientSnapshot) e
/// para montá-los ao vivo em orçamentos antigos, que não têm snapshot.
/// Logo, frase e rodapé NÃO entram no snapshot da empresa: logo e frase são
/// marca da empresa (ao vivo) e o rodapé tem coluna própria no orçamento.
/// </summary>
public static class BudgetPartySnapshot
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string Serialize(BudgetClientDto client)     => JsonSerializer.Serialize(client, Json);
    public static string Serialize(BudgetBusinessDto business) => JsonSerializer.Serialize(business with { FooterText = null, LogoUrl = null, Motto = null }, Json);

    public static BudgetClientDto? DeserializeClient(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<BudgetClientDto>(json, Json);

    public static BudgetBusinessDto? DeserializeBusiness(string? json) =>
        string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<BudgetBusinessDto>(json, Json);

    /// <summary>Dados do cliente (Customer) no momento do orçamento.</summary>
    public static BudgetClientDto BuildClient(Guid fallbackId, ClientCard? client)
    {
        if (client is null)
            return new BudgetClientDto(fallbackId, "—", null, null, null, null, null, null, null, null);

        var addr = client.Address;
        var addrLine = addr is null ? null : $"{addr.PublicPlace}, {addr.Number}".Trim(',', ' ');

        return new BudgetClientDto(
            client.Id, client.Name,
            client.Phone, client.Email,
            client.Document, client.DocumentType,
            addrLine, addr?.City, addr?.State, addr?.PostalCode);
    }

    /// <summary>Dados cadastrais da empresa (Business), sem logo, frase e rodapé.</summary>
    public static BudgetBusinessDto BuildBusiness(UnitInfo? info, BusinessCard? card)
    {
        if (info is null)
            return new BudgetBusinessDto(
                Guid.Empty, "—", "—",
                null, null, null, null, null,
                null, null, null, null, null, null, null,
                null, null);

        var addr = card?.Address;
        return new BudgetBusinessDto(
            info.BusinessId,
            card?.Name ?? info.BusinessName,
            info.BusinessType,
            card?.TaxRegime,
            card?.DocumentNumber,
            card?.DocumentType,
            card?.Phone,
            card?.Email,
            addr?.PublicPlace,
            addr?.Number,
            addr?.Complement,
            addr?.Neighborhood,
            addr?.City  ?? info.City,
            addr?.State ?? info.State,
            addr?.PostalCode,
            FooterText: null,
            LogoUrl:    null);
    }
}
