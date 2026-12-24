using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Contracts;
using ArkaPro.Order.Domain.Entity.Address;
using ArkaPro.Order.Application.Interfaces;

namespace ArkaPro.Order.Application.Services;

/// <summary>
/// Lógica compartilhada entre Create e Update para resolver o endereço de
/// serviço de um orçamento a partir do command. Sempre devolve uma instância
/// nova de <see cref="Address"/> (snapshot) — quem chama é responsável por
/// associá-la ao Budget via <c>SetServiceAddress</c>.
///
/// Reside aqui (e não num handler) porque a regra é idêntica nos dois fluxos
/// e contém validação de entrada que não vale duplicar.
/// </summary>
public static class BudgetServiceAddressResolver
{
    /// <summary>
    /// Devolve a Address (snapshot) baseada na intenção do command. Retorna
    /// null quando o orçamento não deve ter endereço de serviço.
    /// </summary>
    public static Address? Resolve(
        bool atClientAddress,
        BudgetServiceAddressDto? customAddress,
        ClientCard client)
    {
        if (atClientAddress)
        {
            // Snapshot do endereço principal do cliente. O Customer devolve o primeiro
            // endereço da pessoa (o mais antigo); vira uma cópia nova, do orçamento.
            // Cliente sem endereço é permitido (só o nome é obrigatório): o orçamento
            // sai sem local de serviço, que pode ser informado depois na edição.
            return client.Address?.ToEntity();
        }

        if (customAddress is null) return null;
        if (string.IsNullOrWhiteSpace(customAddress.PostalCode) &&
            string.IsNullOrWhiteSpace(customAddress.PublicPlace) &&
            string.IsNullOrWhiteSpace(customAddress.City))
        {
            // Endereço efetivamente vazio — trata como ausência, não como erro,
            // pra UI poder mandar struct vazia sem preocupação.
            return null;
        }

        return Address.Create(
            postalCode:   customAddress.PostalCode  ?? string.Empty,
            publicPlace:  customAddress.PublicPlace ?? string.Empty,
            number:       customAddress.Number      ?? string.Empty,
            city:         customAddress.City        ?? string.Empty,
            state:        customAddress.State       ?? string.Empty,
            country:      customAddress.Country     ?? "Brasil",
            complement:   customAddress.Complement,
            neighborhood: customAddress.Neighborhood);
    }
}
