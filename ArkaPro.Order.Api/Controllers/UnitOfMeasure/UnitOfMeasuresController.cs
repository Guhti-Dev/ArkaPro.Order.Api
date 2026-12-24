using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Order.Application.UseCases.UnitOfMeasures.GetUnitOfMeasures.Contracts;
using ArkaPro.Order.Application.UseCases.UnitOfMeasures.GetUnitOfMeasures.Interfaces;

namespace ArkaPro.Order.Api.Controllers.UnitOfMeasure;

[ApiController]
[Route("api/unit-of-measures")]
[Produces("application/json")]
[Authorize]
public class UnitOfMeasuresController : ControllerBase
{
    private readonly IGetUnitOfMeasuresHandler _handler;

    public UnitOfMeasuresController(IGetUnitOfMeasuresHandler handler)
        => _handler = handler;

    /// <summary>Lista todas as unidades de medida disponíveis</summary>
    /// <response code="200">Lista retornada com sucesso</response>
    [HttpGet]
    [ProducesResponseType(typeof(GetUnitOfMeasuresResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await _handler.HandleAsync(cancellationToken);
        return Ok(result);
    }
}
