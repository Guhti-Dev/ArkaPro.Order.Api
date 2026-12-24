using ArkaPro.Order.Application.Caching;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetSections.DeleteBudgetSection.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetSections.DeleteBudgetSection.Interfaces;
using ArkaPro.Order.Domain.Exceptions;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Application.UseCases.BudgetSections.DeleteBudgetSection.Handlers;

/// <summary>
/// Exclui a divisão do cadastro (some do autocomplete). Os itens que a usavam ficam
/// sem a referência, mas com o nome gravado — orçamentos emitidos não mudam.
/// </summary>
public class DeleteBudgetSectionHandler : IDeleteBudgetSectionHandler
{
    private readonly ICacheInvalidator _invalidator;
    private readonly IBudgetSectionRepository _repo;
    private readonly IUnitOfWork _uow;

    public DeleteBudgetSectionHandler(IBudgetSectionRepository repo, IUnitOfWork uow, ICacheInvalidator invalidator)
    {
        _repo = repo;
        _uow  = uow;
        _invalidator = invalidator;
    }

    public async Task HandleAsync(DeleteBudgetSectionCommand cmd, CancellationToken cancellationToken = default)
    {
        var section = await _repo.GetByIdAsync(cmd.Id, cancellationToken);
        if (section is null || section.BusinessId != cmd.BusinessId)
            throw new NotFoundException("Não encontrado.");
        if (section.IsGeneral)
            throw new DomainException($"\"{Domain.Entity.Budget.BudgetSection.GeneralGroup}\" é a divisão padrão e não pode ser excluída.");

        _repo.Remove(section);
        await _uow.CommitAsync(cancellationToken);
        await _invalidator.SectionsChangedAsync(cmd.BusinessId, cancellationToken);
    }
}
