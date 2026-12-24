using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Order.Application.UseCases.BudgetConfig.GetBudgetSettings.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetConfig.GetBudgetSettings.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetConfig.UpsertBudgetSettings.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetConfig.UpsertBudgetSettings.Interfaces;

namespace ArkaPro.Order.Api.Controllers.Budget;

/// <summary>Configurações do orçamento e condições comerciais padrão da empresa.</summary>
[ApiController]
[Route("api/budget-settings")]
[Produces("application/json")]
[Authorize]
public class BudgetSettingsController : ControllerBase
{
    private readonly IGetBudgetSettingsHandler _getHandler;
    private readonly IUpsertBudgetSettingsHandler _upsertHandler;

    public BudgetSettingsController(IGetBudgetSettingsHandler getHandler, IUpsertBudgetSettingsHandler upsertHandler)
    {
        _getHandler    = getHandler;
        _upsertHandler = upsertHandler;
    }

    /// <summary>Retorna as configurações do orçamento (padrões quando ainda não salvas)</summary>
    [HttpGet]
    [ProducesResponseType(typeof(GetBudgetSettingsResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        return Ok(await _getHandler.HandleAsync(new GetBudgetSettingsQuery(businessId), cancellationToken));
    }

    /// <summary>Salva as configurações do orçamento e as condições comerciais</summary>
    /// <response code="204">Configurações salvas</response>
    /// <response code="400">Validade ou forma de pagamento inválidas</response>
    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upsert([FromBody] UpsertBudgetSettingsBody body, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var terms = body.CommercialTerms;
        await _upsertHandler.HandleAsync(new UpsertBudgetSettingsCommand(
            businessId,
            body.FooterText, body.Motto,
            body.ShowAdditionalAmount, body.ShowMaterialCost, body.ShowDiscount,
            body.AllowServicePriceChange, body.AllowServiceDescriptionChange,
            terms.Validity, terms.ValidityUnit, terms.Payment, terms.PaymentType, terms.Notes,
            body.UseSections, body.SectionLabel, body.QuantityDecimals), cancellationToken);
        return NoContent();
    }
}
