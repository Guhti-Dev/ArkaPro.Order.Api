using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.Services;

/// <summary>
/// Divisões (ambientes, seções…) dos itens de um orçamento. A divisão é opcional por
/// serviço: sem nome = a divisão "Geral" da empresa (criada pelo sistema; o item guarda o
/// nome vazio, então PDF e telas não mudam).
/// Reaproveita as já cadastradas pela empresa — ignorando acento e maiúsculas
/// ("banheiro" = "Banheiro") — e cadastra as novas na mesma transação do orçamento.
/// </summary>
public static class BudgetSectionResolver
{
    /// <summary>O orçamento é dividido quando ao menos um serviço tem divisão.</summary>
    public static bool IsDivided(IEnumerable<string?> itemSectionNames)
        => itemSectionNames.Any(n => !string.IsNullOrWhiteSpace(n));

    /// <returns>Divisão de cada item (sem nome = a "Geral"), na mesma ordem de <paramref name="itemSectionNames"/>.</returns>
    public static async Task<List<BudgetSection>> ResolveAsync(
        IBudgetSectionRepository repository,
        Guid businessId,
        IReadOnlyList<string?> itemSectionNames,
        CancellationToken cancellationToken)
    {
        // Nome limpo de cada item com divisão (valida tamanho e nome reservado) e a chave normalizada
        var names = itemSectionNames
            .Select(n => string.IsNullOrWhiteSpace(n) ? null : BudgetSection.CleanName(n))
            .ToList();
        var keys = names.Select(n => n is null ? null : BudgetSection.Normalize(n)).ToList();

        var byKey = (await repository.GetBySearchKeysAsync(businessId, keys.OfType<string>().Distinct(), cancellationToken))
            .ToDictionary(s => s.SearchKey);

        for (var i = 0; i < keys.Count; i++)
        {
            if (keys[i] is not { } key || byKey.ContainsKey(key)) continue;
            var created = BudgetSection.Create(businessId, names[i]!);
            await repository.AddAsync(created, cancellationToken);
            byKey[key] = created;
        }

        var general = keys.Any(k => k is null) ? await repository.GetOrCreateGeneralAsync(businessId, cancellationToken) : null;
        return keys.Select(k => k is null ? general! : byKey[k]).ToList();
    }

    /// <summary>Nome gravado no item: vazio para a "Geral" (o item não tem divisão).</summary>
    public static string? SnapshotName(BudgetSection section) => section.IsGeneral ? null : section.Name;
}
