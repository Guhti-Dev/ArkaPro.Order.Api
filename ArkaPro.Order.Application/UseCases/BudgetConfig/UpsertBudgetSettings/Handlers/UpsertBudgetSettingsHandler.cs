using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetConfig.UpsertBudgetSettings.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetConfig.UpsertBudgetSettings.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Interfaces;
using Settings = ArkaPro.Order.Domain.Entity.Budget.BudgetSettings;

namespace ArkaPro.Order.Application.UseCases.BudgetConfig.UpsertBudgetSettings.Handlers;

public class UpsertBudgetSettingsHandler : IUpsertBudgetSettingsHandler
{
    private readonly ICacheInvalidator _invalidator;
    private readonly IBudgetSettingsRepository _repo;
    private readonly IUnitOfWork _uow;

    public UpsertBudgetSettingsHandler(IBudgetSettingsRepository repo, IUnitOfWork uow, ICacheInvalidator invalidator)
    {
        _repo = repo;
        _uow  = uow;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(UpsertBudgetSettingsCommand cmd, CancellationToken cancellationToken = default)
    {
        var settings = await _repo.GetSettingsAsync(cmd.BusinessId, cancellationToken);
        if (settings is null)
        {
            settings = Settings.Create(cmd.BusinessId);
            await _repo.AddAsync(settings, cancellationToken);
        }
        settings.Update(
            cmd.FooterText, cmd.Motto,
            cmd.ShowAdditionalAmount, cmd.ShowMaterialCost, cmd.ShowDiscount,
            cmd.AllowServicePriceChange, cmd.AllowServiceDescriptionChange,
            cmd.UseSections, cmd.SectionLabel, cmd.QuantityDecimals);

        var terms = await _repo.GetTermsAsync(cmd.BusinessId, cancellationToken);
        if (terms is null)
        {
            terms = CommercialTerms.Create(cmd.BusinessId);
            await _repo.AddAsync(terms, cancellationToken);
        }
        terms.Update(cmd.Validity, cmd.ValidityUnit, cmd.Payment, cmd.PaymentType, cmd.Notes);

        await _uow.CommitAsync(cancellationToken);
        await _invalidator.BrandingChangedAsync(cmd.BusinessId, cancellationToken);
    }
}
