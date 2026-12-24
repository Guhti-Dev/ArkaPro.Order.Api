using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.Services;
using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudget.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudget.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.Budgets.UpdateBudget.Handlers;

public class UpdateBudgetHandler : IUpdateBudgetHandler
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

    public UpdateBudgetHandler(IClientDirectory clients, IBusinessDirectory units, 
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

    public async Task<UpdateBudgetResult> HandleAsync(UpdateBudgetCommand command, CancellationToken cancellationToken = default)
    {
        var budget = await _budgetRepository.GetByIdAsync(command.Id, cancellationToken);
        if (budget is null)
            throw new NotFoundException("Orçamento não encontrado.");

        var ouBelongsToBusiness = await _units.OperationalUnitBelongsToBusinessAsync(
            budget.OperationalUnitId, command.BusinessId, cancellationToken);
        if (!ouBelongsToBusiness)
            throw new NotFoundException("Orçamento não encontrado.");

        if (budget.Status is BudgetStatus.InExecution or BudgetStatus.Completed or BudgetStatus.Superseded or BudgetStatus.Deleted)
            throw new DomainException("Não é possível editar um orçamento em execução, concluído, substituído ou excluído.");

        var client = await _clients.GetByIdAsync(command.ClientId, cancellationToken);
        if (client is null || client.BusinessId != command.BusinessId)
            throw new NotFoundException("Cliente não encontrado.");

        if (command.Items.Count == 0)
            throw new DomainException("O orçamento deve ter pelo menos um item.");

        var settings = await _settingsRepository.GetSettingsAsync(command.BusinessId, cancellationToken)
            ?? BudgetSettings.Create(command.BusinessId);

        // Divisões: opcionais (dividido = algum serviço com divisão). Pode desfazer sempre;
        // dividir exige a opção ligada — ou o orçamento já ser dividido, que mantém o termo
        // gravado nele mesmo que a opção tenha sido desligada depois.
        var sectionNames = command.Items.Select(i => i.SectionName).ToList();
        var divided = BudgetSectionResolver.IsDivided(sectionNames);
        if (divided && budget.SectionLabel is null && !settings.UseSections)
            throw new DomainException("A divisão de orçamentos está desativada nas configurações.");
        var sectionLabel = divided ? budget.SectionLabel ?? settings.SectionLabel : null;
        // Sem divisão, todos os serviços ficam na "Geral" (preferências de material usam a divisão)
        var sections = await BudgetSectionResolver.ResolveAsync(
            _sectionRepository, command.BusinessId, divided ? sectionNames : sectionNames.Select(_ => (string?)null).ToList(), cancellationToken);

        var newItems = new List<BudgetItem>();
        var sortIndex = 0;
        // Todos os serviços do orçamento numa consulta só (antes: uma por item)
        var servicesById = await _serviceRepository.GetByIdsAsync(command.Items.Select(i => i.ServiceId), cancellationToken);

        foreach (var itemDto in command.Items)
        {
            var service = servicesById.GetValueOrDefault(itemDto.ServiceId);
            if (service is null || service.OperationalUnitId != budget.OperationalUnitId)
                throw new NotFoundException($"Serviço '{itemDto.ServiceId}' não encontrado na unidade operacional.");

            var materials = itemDto.Materials
                .Select(m => BudgetItemMaterial.Create(
                    m.MaterialId, m.Name, m.UnitPrice, m.Quantity, m.MaterialSourceType))
                .ToList();

            var effectiveSortOrder = itemDto.SortOrder > 0 ? itemDto.SortOrder : sortIndex;

            // Preço e descrição: se não é permitido alterá-los, um item que já estava
            // no orçamento mantém os seus (a edição não muda o total sem querer);
            // um serviço novo usa o cadastro.
            var existing = budget.Items.FirstOrDefault(i => i.ServiceId == service.Id);
            var unitPrice = !settings.AllowServicePriceChange && existing is not null
                ? existing.UnitPrice
                : BudgetServiceRules.UnitPrice(settings, itemDto.UnitPrice, service);
            var description = !settings.AllowServiceDescriptionChange && existing is not null
                ? existing.Description
                : BudgetServiceRules.Description(settings, itemDto.Description, service);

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
                effectiveSortOrder,
                sections[sortIndex].Id,
                BudgetSectionResolver.SnapshotName(sections[sortIndex]));

            newItems.Add(item);
            sortIndex++;
        }

        // Condições: as do formulário; sem elas, as da versão atual ou, em
        // orçamentos antigos sem condições gravadas, as padrão da empresa.
        var terms = command.Terms ?? await CurrentTermsAsync(budget, command.BusinessId, cancellationToken);
        CommercialTermsRules.ValidateValidity(terms.Validity);

        // Emissão sempre pelo relógio do servidor (Brasília); a data enviada pelo navegador é ignorada
        var issueDate  = CalendarDate.TodayInBrazil();
        var validUntil = CalendarDate.ValidUntil(issueDate, terms.Validity, terms.ValidityUnit);

        var clientHasAddress = client.Address is not null;
        if (budget.SectionLabel == sectionLabel && !HasChanges(budget, command, terms, newItems, clientHasAddress))
            return new UpdateBudgetResult(budget.Id);

        var publicId       = budget.PublicId;
        var number         = budget.Number;
        var ouId           = budget.OperationalUnitId;
        var previousStatus = budget.Status;

        budget.UpdateStatus(BudgetStatus.Superseded);

        var newBudget = Budget.Create(
            ouId,
            command.ClientId,
            number,
            previousStatus,
            issueDate,
            validUntil,
            command.DiscountAmount,
            command.AdditionalAmount,
            command.Description,
            newItems,
            command.TotalMaterialCost,
            command.MaterialCostPassedThrough,
            command.ShowAdditionalAmount,
            command.ShowMaterialValues,
            command.EnableLinkApproval,
            publicId: publicId,
            openedAt: budget.OpenedAt,          // o mês do orçamento é o da abertura
            decisionDate: budget.DecisionDate); // aprovado/recusado continua no mês da decisão

        // Snapshot: condições e % vêm do formulário; rodapé e empresa continuam os
        // da versão anterior; o cliente só é congelado de novo se foi trocado.
        newBudget.SetSectionLabel(sectionLabel);
        newBudget.SetCommercialTerms(terms.Validity, terms.ValidityUnit, terms.Payment, terms.PaymentType);
        newBudget.SetAdditionalPercent(command.AdditionalPercent);
        // A versão nova continua ligada à análise (ou passa a ser, se a IA preencheu nesta edição)
        newBudget.SetSnapshots(
            budget.FooterText,
            budget.BusinessSnapshot,
            budget.ClientId == command.ClientId
                ? budget.ClientSnapshot
                : BudgetPartySnapshot.Serialize(BudgetPartySnapshot.BuildClient(client.Id, client)));

        // Preserva o SecureCode da versão anterior quando a aprovação online
        // continua ativa — o cliente já recebeu esse código no link enviado;
        // regenerar agora invalidaria o que ele tem em mãos.
        var hadLinkApproval     = budget.EnableLinkApproval;
        var preservedSecureCode = command.EnableLinkApproval && hadLinkApproval && !string.IsNullOrEmpty(budget.SecureCode);
        if (preservedSecureCode)
        {
            newBudget.RestoreSecureCode(budget.SecureCode!);
        }

        // Endereço de serviço — snapshot novo a cada edição. A versão Superseded
        // mantém sua própria cópia (já persistida), preservando o histórico.
        var serviceAddress = BudgetServiceAddressResolver.Resolve(
            command.ServiceAtClientAddress, command.ServiceAddress, client);
        if (serviceAddress is not null)
            newBudget.SetServiceAddress(serviceAddress, command.ServiceAtClientAddress);

        if (command.ServiceDistanceKm.HasValue)
            newBudget.SetServiceDistanceKm(command.ServiceDistanceKm.Value);

        await _budgetRepository.AddAsync(newBudget, cancellationToken);
        await _unitOfWork.CommitAsync(cancellationToken);
        await _invalidator.BudgetChangedAsync(command.BusinessId, cancellationToken);

        // Dispara email do código quando ele acabou de ser gerado — ou seja,
        // quando o toggle transitou de off→on nesta edição. Quando o código
        // foi preservado (toggle já estava on), o cliente já tem em mãos.
        if (newBudget.EnableLinkApproval && !preservedSecureCode)
        {
            // Recarrega o cliente (contatos atuais no Customer) pra ter o email
            var clientRecord = await _clients.GetByIdAsync(newBudget.ClientId, cancellationToken);
            if (clientRecord is not null)
                await _secureCodeNotifier.NotifyAsync(newBudget, clientRecord, cancellationToken);
        }


        return new UpdateBudgetResult(newBudget.Id);
    }

    private async Task<BudgetTermsDto> CurrentTermsAsync(Budget budget, Guid businessId, CancellationToken cancellationToken)
    {
        if (budget.Validity is { } validity && budget.ValidityUnit is { } unit)
            return new BudgetTermsDto(validity, unit, budget.Payment, budget.PaymentType);

        var t = await _settingsRepository.GetTermsAsync(businessId, cancellationToken)
            ?? CommercialTerms.Create(businessId);
        return new BudgetTermsDto(t.Validity, t.ValidityUnit, t.Payment, t.PaymentType);
    }

    private static bool HasChanges(Budget budget, UpdateBudgetCommand command, BudgetTermsDto terms, List<BudgetItem> newItems, bool clientHasAddress)
    {
        if (budget.ClientId        != command.ClientId)                            return true;
        if (budget.DiscountAmount  != command.DiscountAmount)                      return true;
        if (budget.AdditionalAmount != command.AdditionalAmount)                   return true;
        if ((budget.Description?.Trim() ?? "") != (command.Description?.Trim() ?? "")) return true;
        if (budget.MaterialCostPassedThrough != command.MaterialCostPassedThrough) return true;
        if (budget.ShowAdditionalAmount      != command.ShowAdditionalAmount)      return true;
        if (budget.ShowMaterialValues        != command.ShowMaterialValues)        return true;
        // Toggle do Link de aprovação também conta como mudança — sem isso, o
        // prestador não consegue desativar o link pra liberar a aprovação manual.
        if (budget.EnableLinkApproval        != command.EnableLinkApproval)        return true;
        // Endereço de serviço: detecta mudança de intenção (cliente vs custom)
        // OU edição de qualquer campo do endereço custom. Snapshot atual está
        // em budget.ServiceAddresses (0..1 pelo design).
        if (budget.ServiceAtClientAddress != command.ServiceAtClientAddress)       return true;
        if (ServiceAddressChanged(budget, command, clientHasAddress))              return true;
        if (budget.ServiceDistanceKm != command.ServiceDistanceKm)                 return true;
        if (budget.Validity     != terms.Validity)                                 return true;
        if (budget.ValidityUnit != terms.ValidityUnit)                             return true;
        if (budget.Payment      != terms.Payment)                                  return true;
        if (budget.PaymentType  != terms.PaymentType)                              return true;
        var newPercent = command.AdditionalPercent.HasValue ? Math.Round(command.AdditionalPercent.Value, 2) : (decimal?)null;
        if (budget.AdditionalPercent != newPercent)                                return true;

        var newMatCost = command.TotalMaterialCost.HasValue
            ? Math.Round(command.TotalMaterialCost.Value, 2) : (decimal?)null;
        if (budget.TotalMaterialCost != newMatCost) return true;

        if (budget.Items.Count != newItems.Count) return true;

        var existing = budget.Items.OrderBy(i => i.SortOrder).ThenBy(i => i.Id).ToList();
        var incoming = newItems.OrderBy(i => i.SortOrder).ThenBy(i => i.ServiceId).ToList();

        for (var i = 0; i < existing.Count; i++)
        {
            var e = existing[i];
            var n = incoming[i];
            if (e.ServiceId        != n.ServiceId)        return true;
            if (e.Quantity         != n.Quantity)         return true;
            if (e.UnitPrice        != n.UnitPrice)        return true;
            if (e.DiscountAmount   != n.DiscountAmount)   return true;
            if (e.AdditionalAmount != n.AdditionalAmount) return true;
            if ((e.Description?.Trim() ?? "") != (n.Description?.Trim() ?? "")) return true;
            if ((e.SectionName ?? "") != (n.SectionName ?? ""))                  return true;

            if (e.Materials.Count != n.Materials.Count) return true;

            var eMats = e.Materials.OrderBy(m => m.Name).ToList();
            var nMats = n.Materials.OrderBy(m => m.Name).ToList();
            for (var j = 0; j < eMats.Count; j++)
            {
                if (eMats[j].Name              != nMats[j].Name)              return true;
                if (eMats[j].UnitPrice         != nMats[j].UnitPrice)         return true;
                if (eMats[j].Quantity          != nMats[j].Quantity)          return true;
                if (eMats[j].MaterialSourceType != nMats[j].MaterialSourceType) return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Compara o endereço atual do orçamento com o que veio no command.
    /// Considera mudança quando:
    ///  - havia endereço e agora não há (ou vice-versa);
    ///  - algum campo do endereço custom difere do atual.
    /// Não compara quando ServiceAtClientAddress=true (snapshot do cliente
    /// é tratado como inalterado nesse fluxo — se mudou, o teste anterior
    /// de ServiceAtClientAddress já capturou).
    /// </summary>
    private static bool ServiceAddressChanged(Budget budget, UpdateBudgetCommand command, bool clientHasAddress)
    {
        var current = budget.ServiceAddresses.FirstOrDefault()?.Address;

        if (command.ServiceAtClientAddress)
        {
            // Quando vem "do cliente", só checa presença — o snapshot foi feito
            // com base no cliente; mudanças no Person não devem disparar nova versão.
            // Cliente sem endereço: o orçamento também fica sem, então não é mudança.
            return current is null && clientHasAddress;
        }

        var incoming = command.ServiceAddress;
        var incomingEmpty = incoming is null
            || (string.IsNullOrWhiteSpace(incoming.PostalCode)
                && string.IsNullOrWhiteSpace(incoming.PublicPlace)
                && string.IsNullOrWhiteSpace(incoming.City));

        if (current is null && incomingEmpty)        return false;
        if (current is null || incomingEmpty)        return true;

        return Norm(current.PostalCode)   != Norm(incoming!.PostalCode)
            || Norm(current.PublicPlace)  != Norm(incoming.PublicPlace)
            || Norm(current.Number)       != Norm(incoming.Number)
            || Norm(current.Complement)   != Norm(incoming.Complement)
            || Norm(current.Neighborhood) != Norm(incoming.Neighborhood)
            || Norm(current.City)         != Norm(incoming.City)
            || Norm(current.State)        != Norm(incoming.State);

        static string Norm(string? s) => (s ?? string.Empty).Trim();
    }
}
