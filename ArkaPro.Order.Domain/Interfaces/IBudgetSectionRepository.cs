using ArkaPro.Order.Domain.Common;
using ArkaPro.Order.Domain.Entity.Budget;

namespace ArkaPro.Order.Domain.Interfaces;

/// <summary>Divisões do orçamento (ambientes, seções, etapas…) cadastradas pela empresa.</summary>
public interface IBudgetSectionRepository
{
    /// <summary>Busca paginada por nome (ignora acentos e maiúsculas), período pela data de cadastro.</summary>
    Task<PagedList<BudgetSection>> SearchAsync(Guid businessId, ListFilter filter, CancellationToken cancellationToken = default);

    Task<BudgetSection?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Divisões da empresa cujo nome normalizado está em <paramref name="searchKeys"/>.</summary>
    Task<List<BudgetSection>> GetBySearchKeysAsync(Guid businessId, IEnumerable<string> searchKeys, CancellationToken cancellationToken = default);

    /// <summary>Nº de orçamentos atuais (não substituídos nem excluídos) que usam cada divisão.</summary>
    Task<Dictionary<Guid, int>> GetUsageCountsAsync(IEnumerable<Guid> sectionIds, CancellationToken cancellationToken = default);

    /// <summary>A divisão "Geral" da empresa (rastreada); cria se faltar (grava no próximo commit).</summary>
    Task<BudgetSection> GetOrCreateGeneralAsync(Guid businessId, CancellationToken cancellationToken = default);

    Task AddAsync(BudgetSection section, CancellationToken cancellationToken = default);
    void Remove(BudgetSection section);
}
