using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Interfaces;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Handlers;

public class GetBudgetByIdHandler : IGetBudgetByIdHandler
{
    private readonly IClientDirectory _clients;
    private readonly IBusinessDirectory _units;
    private readonly IBudgetRepository _budgetRepository;
    private readonly IBudgetSettingsRepository _settingsRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IStorageService _storage;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;

    public GetBudgetByIdHandler(IClientDirectory clients, IBusinessDirectory units, 
        IBudgetRepository budgetRepository,
        IBudgetSettingsRepository settingsRepository,
        IServiceRepository serviceRepository,
        IStorageService storage,
        ICacheService cache,
        CacheKeys keys)
    {
        _clients = clients;
        _units = units;
        _budgetRepository   = budgetRepository;
        _settingsRepository = settingsRepository;
        _serviceRepository  = serviceRepository;
        _storage            = storage;
        _cache              = cache;
        _keys               = keys;
    }

    /// <summary>
    /// A autorização (empresa dona; código do link público) é checada SEMPRE no banco, numa
    /// consulta leve. Só depois o orçamento montado vem do cache — que nunca decide acesso.
    /// </summary>
    public async Task<GetBudgetByIdResult> HandleAsync(
        GetBudgetByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var access = await _budgetRepository.GetAccessInfoAsync(query.Id, query.UsePublicId, cancellationToken)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        if (query.BusinessId.HasValue)
        {
            // Autenticado: só a empresa dona enxerga
            if (access.BusinessId != query.BusinessId.Value)
                throw new NotFoundException("Orçamento não encontrado.");
        }
        else if (query.UsePublicId && access.EnableLinkApproval)
        {
            // Acesso público a orçamento com aprovação online — exige o
            // código que foi compartilhado junto com o link. Comparação
            // case-insensitive porque o cliente pode digitar minúsculas.
            if (string.IsNullOrWhiteSpace(query.SecureCode))
                throw new UnauthorizedException("Código de aprovação é obrigatório.");
            if (!string.Equals(access.SecureCode, query.SecureCode.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedException("Código de aprovação inválido.");
        }

        // Depende do próprio orçamento (e cliente) e da marca ao vivo: logo, frase, formato, imagens
        var key = await _keys.ForBusinessAsync(access.BusinessId, "budget", new { access.Id }, cancellationToken,
            CacheArea.Budgets, CacheArea.Branding);
        return await _cache.GetOrSetAsync(key, ct => LoadAsync(access.Id, access.BusinessId, ct), CacheTtl.BudgetDetail, cancellationToken);
    }

    /// <summary>Monta o orçamento completo (sem checar acesso — feito antes, em <see cref="HandleAsync"/>).</summary>
    private async Task<GetBudgetByIdResult> LoadAsync(Guid budgetId, Guid businessId, CancellationToken cancellationToken)
    {
        var budget = await _budgetRepository.GetByIdAsync(budgetId, cancellationToken)
            ?? throw new NotFoundException("Orçamento não encontrado.");

        var businessInfo = await _units.GetUnitAsync(budget.OperationalUnitId, cancellationToken);

        var profileBusinessId = businessId;
        var profile = profileBusinessId != Guid.Empty
            ? await _units.GetCardAsync(profileBusinessId, cancellationToken)
            : null;
        var settings = profileBusinessId != Guid.Empty
            ? await _settingsRepository.GetSettingsAsync(profileBusinessId, cancellationToken)
            : null;

        // Empresa e cliente: os dados congelados na criação. Orçamentos antigos
        // (sem snapshot) continuam lendo os cadastros ao vivo.
        var clientDto = BudgetPartySnapshot.DeserializeClient(budget.ClientSnapshot)
            ?? BudgetPartySnapshot.BuildClient(budget.ClientId,
                await _clients.GetByIdAsync(budget.ClientId, cancellationToken));

        // Logo e frase são marca da empresa (sempre as atuais); o rodapé é o do orçamento.
        var logoUrl = !string.IsNullOrWhiteSpace(profile?.LogoKey) ? _storage.GetUrl(profile!.LogoKey!) : null;
        var businessDto = (BudgetPartySnapshot.DeserializeBusiness(budget.BusinessSnapshot)
                ?? BudgetPartySnapshot.BuildBusiness(businessInfo, profile))
            with { FooterText = budget.FooterText, LogoUrl = logoUrl, Motto = settings?.Motto };

        // Imagem do serviço: ilustração atual do cadastro (como a logo, não é snapshot —
        // a imagem anterior é apagada do storage quando trocada).
        var imageKeys = await _serviceRepository.GetImageKeysAsync(
            budget.Items.Select(i => i.ServiceId), cancellationToken);

        var itemDtos = budget.Items
            .OrderBy(i => i.SortOrder).ThenBy(i => i.Id)
            .Select(i => new BudgetItemDetailDto(
                i.Id, i.ServiceId, i.ServiceNameSnapshot, i.UnitOfMeasureSymbol,
                i.UnitPrice, i.Quantity, i.TotalPrice,
                i.DiscountAmount, i.AdditionalAmount, i.FinalPrice, i.Description, i.SortOrder,
                i.Materials.Select(m => new BudgetMaterialDetailDto(
                    m.Id, m.MaterialId, m.Name, m.UnitPrice, m.Quantity, m.TotalPrice,
                    m.MaterialSourceType.ToString())).ToList(),
                imageKeys.TryGetValue(i.ServiceId, out var imageKey) ? _storage.GetUrl(imageKey) : null,
                i.SectionName
            )).ToList();

        var svcAddr = budget.ServiceAddresses.FirstOrDefault()?.Address;
        var serviceAddressDto = svcAddr is null ? null : new BudgetServiceAddressDetailDto(
            svcAddr.PostalCode, svcAddr.PublicPlace, svcAddr.Number,
            svcAddr.Complement, svcAddr.Neighborhood,
            svcAddr.City, svcAddr.State, svcAddr.Country);

        // SecureCode propositalmente NÃO é exposto — nem pro prestador
        // autenticado, nem pro cliente público. É segredo do cliente e vai
        // somente por email (ver BudgetSecureCodeNotifier).
        return new GetBudgetByIdResult(
            budget.Id, budget.PublicId, budget.Number, budget.Status.ToString(),
            budget.IssueDate, budget.ValidUntil,
            budget.SubTotal, budget.DiscountAmount, budget.AdditionalAmount, budget.Total,
            budget.TotalMaterialCost, budget.MaterialCostPassedThrough, budget.Profit,
            budget.ShowAdditionalAmount, budget.ShowMaterialValues,
            budget.Description, budget.CreatedAt,
            budget.EnableLinkApproval,
            budget.ServiceAtClientAddress, serviceAddressDto,
            budget.ServiceDistanceKm,
            clientDto, businessDto, itemDtos,
            budget.Validity, budget.ValidityUnit?.ToString(),
            budget.Payment, budget.PaymentType?.ToString(),
            budget.AdditionalPercent,
            budget.SectionLabel,
            settings?.QuantityDecimals);
    }
}
