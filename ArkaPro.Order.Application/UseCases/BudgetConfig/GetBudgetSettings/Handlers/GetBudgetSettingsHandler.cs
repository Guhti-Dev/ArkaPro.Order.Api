using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.UseCases.BudgetConfig.GetBudgetSettings.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetConfig.GetBudgetSettings.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Interfaces;
using Settings = ArkaPro.Order.Domain.Entity.Budget.BudgetSettings;

namespace ArkaPro.Order.Application.UseCases.BudgetConfig.GetBudgetSettings.Handlers;

public class GetBudgetSettingsHandler : IGetBudgetSettingsHandler
{
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;
    private readonly IBudgetSettingsRepository _repo;

    public GetBudgetSettingsHandler(IBudgetSettingsRepository repo, ICacheService cache, CacheKeys keys) {
        _repo = repo;
        _cache = cache;
        _keys  = keys;
    }

    public async Task<GetBudgetSettingsResult> HandleAsync(
        GetBudgetSettingsQuery query, CancellationToken cancellationToken = default)
    {
        var key = await _keys.ForBusinessAsync(query.BusinessId, "budget-settings", null, cancellationToken, CacheArea.Branding);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(query, ct), CacheTtl.Reference, cancellationToken);
    }

    private async Task<GetBudgetSettingsResult> LoadAsync(
        GetBudgetSettingsQuery query, CancellationToken cancellationToken = default)
    {
        // Sem registro ainda: devolve os padrões (nada é gravado numa leitura)
        var s = await _repo.GetSettingsAsync(query.BusinessId, cancellationToken) ?? Settings.Create(query.BusinessId);
        var t = await _repo.GetTermsAsync(query.BusinessId, cancellationToken) ?? CommercialTerms.Create(query.BusinessId);

        return new GetBudgetSettingsResult(
            s.FooterText, s.Motto,
            s.ShowAdditionalAmount, s.ShowMaterialCost, s.ShowDiscount,
            s.AllowServicePriceChange, s.AllowServiceDescriptionChange,
            new CommercialTermsDto(t.Validity, t.ValidityUnit.ToString(), t.Payment, t.PaymentType.ToString(), t.Notes),
            s.UseSections, s.SectionLabel, s.QuantityDecimals);
    }
}
