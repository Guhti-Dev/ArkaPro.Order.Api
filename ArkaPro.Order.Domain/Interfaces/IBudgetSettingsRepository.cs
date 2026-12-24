using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Domain.Interfaces;

/// <summary>Configurações do orçamento e condições comerciais padrão da empresa.</summary>
public interface IBudgetSettingsRepository
{
    /// <summary>Configurações da empresa, ou null se ainda não foram salvas (usar os padrões).</summary>
    Task<BudgetSettings?> GetSettingsAsync(Guid businessId, CancellationToken cancellationToken = default);

    /// <summary>Condições comerciais da empresa, ou null se ainda não foram salvas (usar os padrões).</summary>
    Task<CommercialTerms?> GetTermsAsync(Guid businessId, CancellationToken cancellationToken = default);

    Task AddAsync(BudgetSettings settings, CancellationToken cancellationToken = default);
    Task AddAsync(CommercialTerms terms, CancellationToken cancellationToken = default);
}
