using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetPublicPreflight.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetPublicPreflight.Interfaces;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetBudgetPublicPreflight.Handlers;

/// <summary>
/// Primeira chamada da página do cliente (antes do código de segurança): diz se o
/// orçamento existe, se pede código e mostra empresa/cliente/número. A versão ativa
/// do link é resolvida sempre no banco (consulta leve); o resumo vem do cache.
/// </summary>
public class GetBudgetPublicPreflightHandler : IGetBudgetPublicPreflightHandler
{
    private readonly IClientDirectory _clients;
    private readonly IBusinessDirectory _units;
    private readonly IBudgetRepository _budgetRepository;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;

    public GetBudgetPublicPreflightHandler(IClientDirectory clients, IBusinessDirectory units, 
        IBudgetRepository budgetRepository,
        ICacheService cache,
        CacheKeys keys)
    {
        _clients = clients;
        _units = units;
        _budgetRepository = budgetRepository;
        _cache            = cache;
        _keys             = keys;
    }

    public async Task<GetBudgetPublicPreflightResult> HandleAsync(GetBudgetPublicPreflightQuery query, CancellationToken cancellationToken = default)
    {
        var access = await _budgetRepository.GetAccessInfoAsync(query.PublicId, byPublicId: true, cancellationToken);
        if (access is null)
            return new GetBudgetPublicPreflightResult(false, false, null, null, null, null);

        // Mostra status, número, nome da empresa (marca) e do cliente (cliente mexe na área Budgets)
        var key = await _keys.ForBusinessAsync(access.BusinessId, "preflight", new { access.Id }, cancellationToken,
            CacheArea.Budgets, CacheArea.Branding);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(access.Id, ct), CacheTtl.BudgetDetail, cancellationToken);
    }

    private async Task<GetBudgetPublicPreflightResult> LoadAsync(Guid budgetId, CancellationToken cancellationToken)
    {
        var budget = await _budgetRepository.GetByIdAsync(budgetId, cancellationToken);
        if (budget is null)
            return new GetBudgetPublicPreflightResult(false, false, null, null, null, null);

        var businessInfo = await _units.GetUnitAsync(
            budget.OperationalUnitId, cancellationToken);

        var client = await _clients.GetByIdAsync(budget.ClientId, cancellationToken);

        return new GetBudgetPublicPreflightResult(
            Found: true,
            RequiresSecureCode: budget.EnableLinkApproval,
            Status: budget.Status.ToString(),
            Number: budget.Number,
            BusinessName: businessInfo?.BusinessName,
            ClientName: client?.Name);
    }
}
