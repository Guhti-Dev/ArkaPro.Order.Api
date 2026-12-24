using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetSections.RenameBudgetSection.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetSections.RenameBudgetSection.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.BudgetSections.RenameBudgetSection.Handlers;

/// <summary>Renomeia a divisão para os próximos orçamentos; os já emitidos mantêm o nome gravado.</summary>
public class RenameBudgetSectionHandler : IRenameBudgetSectionHandler
{
    private readonly ICacheInvalidator _invalidator;
    private readonly IBudgetSectionRepository _repo;
    private readonly IUnitOfWork _uow;

    public RenameBudgetSectionHandler(IBudgetSectionRepository repo, IUnitOfWork uow, ICacheInvalidator invalidator)
    {
        _repo = repo;
        _uow  = uow;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(RenameBudgetSectionCommand cmd, CancellationToken cancellationToken = default)
    {
        var section = await _repo.GetByIdAsync(cmd.Id, cancellationToken);
        if (section is null || section.BusinessId != cmd.BusinessId)
            throw new NotFoundException("Não encontrado.");
        if (section.IsGeneral)
            throw new DomainException($"\"{BudgetSection.GeneralGroup}\" é a divisão padrão e não pode ser renomeada.");

        var key = BudgetSection.Normalize(BudgetSection.CleanName(cmd.Name));
        var clash = await _repo.GetBySearchKeysAsync(cmd.BusinessId, [key], cancellationToken);
        if (clash.Any(s => s.Id != section.Id))
            throw new DomainException($"Já existe \"{clash[0].Name}\" cadastrado.");

        section.Rename(cmd.Name);
        await _uow.CommitAsync(cancellationToken);
        await _invalidator.SectionsChangedAsync(cmd.BusinessId, cancellationToken);
    }
}
