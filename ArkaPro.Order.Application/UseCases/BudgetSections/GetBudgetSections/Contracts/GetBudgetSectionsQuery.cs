using ArkaPro.Order.Domain.Common;

namespace ArkaPro.Order.Application.UseCases.BudgetSections.GetBudgetSections.Contracts;

/// <param name="Filter">Busca por nome (sem acento/maiúsculas), período de cadastro e paginação.</param>
public record GetBudgetSectionsQuery(Guid BusinessId, ListFilter? Filter = null);

public record GetBudgetSectionsResult(
    List<BudgetSectionDto> Sections,
    int TotalCount = 0,
    int? Page = null,
    int? PageSize = null);

/// <param name="UsageCount">Nº de orçamentos atuais que usam a divisão.</param>
public record BudgetSectionDto(Guid Id, string Name, int UsageCount, DateTime CreatedAt);
