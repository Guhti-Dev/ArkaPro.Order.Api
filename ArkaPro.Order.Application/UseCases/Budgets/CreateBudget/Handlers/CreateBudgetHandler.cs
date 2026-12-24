using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Handlers;

public class CreateBudgetHandler : ICreateBudgetHandler
{
    private readonly IClientDirectory _clients;
    private readonly IBusinessDirectory _units;
    private readonly ICacheInvalidator _invalidator;
    private readonly IBudgetRepository _budgetRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBudgetSecureCodeNotifier _secureCodeNotifier;
    private readonly IBudgetSettingsRepository _settingsRepository;
    private readonly IBudgetSectionRepository _sectionRepository;

    public CreateBudgetHandler(IClientDirectory clients, IBusinessDirectory units, 
        IBudgetRepository budgetRepository,
        IServiceRepository serviceRepository,
        IUnitOfWork unitOfWork,
        IBudgetSecureCodeNotifier secureCodeNotifier,
        IBudgetSettingsRepository settingsRepository,
        IBudgetSectionRepository sectionRepository, ICacheInvalidator invalidator)
    {
        _clients = clients;
        _units = units;
        _budgetRepository   = budgetRepository;
        _serviceRepository  = serviceRepository;
        _unitOfWork         = unitOfWork;
        _secureCodeNotifier = secureCodeNotifier;
        _settingsRepository = settingsRepository;
        _sectionRepository  = sectionRepository;
        _invalidator = invalidator;
    }

    public async Task<CreateBudgetResult> HandleAsync(
        CreateBudgetCommand command,
        CancellationToken cancellationToken = default)
    {
        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            command.OperationalUnitId, command.BusinessId, cancellationToken);
        if (!ouBelongsToBusiness)
            throw new DomainException("Unidade operacional não pertence à empresa informada.");

        var client = await _clients.GetByIdAsync(command.ClientId, cancellationToken);
        if (client is null || client.BusinessId != command.BusinessId)
            throw new NotFoundException("Cliente não encontrado.");

        if (command.Items.Count == 0)
            throw new DomainException("O orçamento deve ter pelo menos um item.");

        var settings = await _settingsRepository.GetSettingsAsync(command.BusinessId, cancellationToken)
            ?? BudgetSettings.Create(command.BusinessId);

        // Divisões (ambientes, seções…): opcionais em cada orçamento. Dividido = algum
        // serviço com divisão; os sem divisão formam o grupo "Geral".
        var sectionNames = command.Items.Select(i => i.SectionName).ToList();
        var divided = BudgetSectionResolver.IsDivided(sectionNames);
        if (divided && !settings.UseSections)
            throw new DomainException("A divisão de orçamentos está desativada nas configurações.");
        // Sem divisão, todos os serviços ficam na "Geral" (preferências de material usam a divisão)
        var sections = await BudgetSectionResolver.ResolveAsync(
            _sectionRepository, command.BusinessId, divided ? sectionNames : sectionNames.Select(_ => (string?)null).ToList(), cancellationToken);

        var items = new List<BudgetItem>();
        // Todos os serviços do orçamento numa consulta só (antes: uma por item)
        var servicesById = await _serviceRepository.GetByIdsAsync(command.Items.Select(i => i.ServiceId), cancellationToken);

        foreach (var (itemDto, index) in command.Items.Select((dto, idx) => (dto, idx)))
        {
            var service = servicesById.GetValueOrDefault(itemDto.ServiceId);
            if (service is null || service.OperationalUnitId != command.OperationalUnitId)
                throw new NotFoundException($"Serviço '{itemDto.ServiceId}' não encontrado na unidade operacional.");

            var materials = itemDto.Materials
                .Select(m => BudgetItemMaterial.Create(
                    m.MaterialId, m.Name, m.UnitPrice, m.Quantity, m.MaterialSourceType))
                .ToList();

            // Preço e descrição: os informados pelo prestador, se as configurações
            // permitirem alterá-los; senão, sempre os do cadastro do serviço.
            var unitPrice = BudgetServiceRules.UnitPrice(settings, itemDto.UnitPrice, service);
            var description = BudgetServiceRules.Description(settings, itemDto.Description, service);

            var item = BudgetItem.Create(
                service.Id,
                service.Name,
                service.UnitOfMeasure?.Symbol ?? "un",
                unitPrice,
                itemDto.Quantity,
                itemDto.DiscountAmount,
                itemDto.AdditionalAmount,
                description,
                materials,
                itemDto.SortOrder,
                sections[index].Id,
                BudgetSectionResolver.SnapshotName(sections[index]));

            items.Add(item);
        }

        var count = await _budgetRepository.CountByOperationalUnitAsync(
            command.OperationalUnitId, cancellationToken);
        var number = $"#{count + 1:D3}";

        // Condições: as do formulário ou, sem elas, as padrão da empresa
        var terms = command.Terms ?? await DefaultTermsAsync(command.BusinessId, cancellationToken);
        CommercialTermsRules.ValidateValidity(terms.Validity);

        // Emissão sempre pelo relógio do servidor (Brasília); a data enviada pelo navegador é ignorada
        var issueDate  = CalendarDate.TodayInBrazil();
        var validUntil = CalendarDate.ValidUntil(issueDate, terms.Validity, terms.ValidityUnit);
        var status = command.InitialStatus ?? BudgetStatus.Draft;

        var budget = Budget.Create(
            command.OperationalUnitId,
            command.ClientId,
            number,
            status,
            issueDate,
            validUntil,
            command.DiscountAmount,
            command.AdditionalAmount,
            command.Description,
            items,
            command.TotalMaterialCost,
            command.MaterialCostPassedThrough,
            command.ShowAdditionalAmount,
            command.ShowMaterialValues,
            command.EnableLinkApproval);

        // Endereço de serviço — sempre snapshot. Vide BudgetAddress.cs para
        // a justificativa (preservar imutabilidade histórica do orçamento).
        var serviceAddress = BudgetServiceAddressResolver.Resolve(
            command.ServiceAtClientAddress, command.ServiceAddress, client);
        if (serviceAddress is not null)
            budget.SetServiceAddress(serviceAddress, command.ServiceAtClientAddress);

        // Distância foi calculada client-side (endpoint /calculate-distance);
        // só armazenamos. Null permanece null — orçamentos sem endereço/cálculo.
        if (command.ServiceDistanceKm.HasValue)
            budget.SetServiceDistanceKm(command.ServiceDistanceKm.Value);

        // Snapshot: condições, % de acréscimo, rodapé e dados de empresa/cliente
        // ficam gravados neste orçamento — mudar cadastros depois não o altera.
        budget.SetSectionLabel(divided ? settings.SectionLabel : null);
        budget.SetCommercialTerms(terms.Validity, terms.ValidityUnit, terms.Payment, terms.PaymentType);
        budget.SetAdditionalPercent(command.AdditionalPercent);

        var businessInfo = await _units.GetUnitAsync(command.OperationalUnitId, cancellationToken);
        var profile      = await _units.GetCardAsync(command.BusinessId, cancellationToken);
        budget.SetSnapshots(
            settings.FooterText,
            BudgetPartySnapshot.Serialize(BudgetPartySnapshot.BuildBusiness(businessInfo, profile)),
            BudgetPartySnapshot.Serialize(BudgetPartySnapshot.BuildClient(client.Id, client)));

        await _budgetRepository.AddAsync(budget, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        await _invalidator.BudgetChangedAsync(command.BusinessId, cancellationToken);

        // Pós-commit: dispara o email com o código pro cliente (best-effort).
        // O código NÃO é retornado na response — só vai pro cliente via email.
        await _secureCodeNotifier.NotifyAsync(budget, client, cancellationToken);


        return new CreateBudgetResult(budget.Id, budget.Number, budget.Total, budget.Status.ToString());
    }

    private async Task<BudgetTermsDto> DefaultTermsAsync(Guid businessId, CancellationToken cancellationToken)
    {
        var t = await _settingsRepository.GetTermsAsync(businessId, cancellationToken)
            ?? CommercialTerms.Create(businessId);
        return new BudgetTermsDto(t.Validity, t.ValidityUnit, t.Payment, t.PaymentType);
    }
}
