using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Order.Application.UseCases.BudgetSections.DeleteBudgetSection.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetSections.DeleteBudgetSection.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetSections.GetBudgetSections.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetSections.GetBudgetSections.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetSections.RenameBudgetSection.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetSections.RenameBudgetSection.Interfaces;

namespace ArkaPro.Order.Api.Controllers.Budget;

/// <summary>
/// Divisões do orçamento (ambientes, seções, etapas…) da empresa. São criadas ao
/// salvar um orçamento que as usa; aqui só se lista, renomeia e exclui.
/// </summary>
[ApiController]
[Route("api/budget-sections")]
[Produces("application/json")]
[Authorize]
public class BudgetSectionsController : ControllerBase
{
    private readonly IGetBudgetSectionsHandler _getHandler;
    private readonly IRenameBudgetSectionHandler _renameHandler;
    private readonly IDeleteBudgetSectionHandler _deleteHandler;

    public BudgetSectionsController(
        IGetBudgetSectionsHandler getHandler,
        IRenameBudgetSectionHandler renameHandler,
        IDeleteBudgetSectionHandler deleteHandler)
    {
        _getHandler    = getHandler;
        _renameHandler = renameHandler;
        _deleteHandler = deleteHandler;
    }

    /// <summary>Lista as divisões (também usado pelo autocomplete do orçamento, com pageSize pequeno)</summary>
    [HttpGet]
    [ProducesResponseType(typeof(GetBudgetSectionsResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] ListQueryParams list, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        return Ok(await _getHandler.HandleAsync(new GetBudgetSectionsQuery(businessId, list.ToFilter()), cancellationToken));
    }

    /// <summary>Renomeia (orçamentos já emitidos mantêm o nome antigo)</summary>
    /// <response code="400">Nome vazio, longo demais ou já usado por outra divisão</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Rename(Guid id, [FromBody] RenameBudgetSectionBody body, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _renameHandler.HandleAsync(new RenameBudgetSectionCommand(id, businessId, body.Name), cancellationToken);
        return NoContent();
    }

    /// <summary>Exclui do cadastro (orçamentos já emitidos mantêm o nome gravado)</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _deleteHandler.HandleAsync(new DeleteBudgetSectionCommand(id, businessId), cancellationToken);
        return NoContent();
    }
}
