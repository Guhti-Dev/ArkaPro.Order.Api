using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Handlers;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.CreateBudgetAnalysis.Interfaces;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.GetBudgetAnalysis.Contracts;
using ArkaPro.Order.Application.UseCases.BudgetAnalyses.GetBudgetAnalysis.Interfaces;

namespace ArkaPro.Order.Api.Controllers.BudgetAnalyses;

/// <summary>Orçamento com IA: envia planta/imagem + instrução e acompanha a análise.</summary>
[ApiController]
[Route("api/budget-analyses")]
[Produces("application/json")]
[Authorize]
public class BudgetAnalysesController : ControllerBase
{
    /// <summary>5 arquivos de até 20 MB + folga do multipart.</summary>
    private const long MaxRequestBytes = CreateBudgetAnalysisHandler.MaxFiles * CreateBudgetAnalysisHandler.MaxFileBytes + 1024 * 1024;

    private readonly ICreateBudgetAnalysisHandler _createHandler;
    private readonly IGetBudgetAnalysisHandler _getHandler;

    public BudgetAnalysesController(ICreateBudgetAnalysisHandler createHandler, IGetBudgetAnalysisHandler getHandler)
    {
        _createHandler = createHandler;
        _getHandler    = getHandler;
    }

    /// <summary>
    /// Envia plantas/imagens (PDF, PNG, JPG, WEBP — até 5, 20 MB cada) e o pedido
    /// ("orçamento de forro para esta planta"). A análise roda em segundo plano:
    /// acompanhe por GET /api/budget-analyses/{id}.
    /// </summary>
    /// <response code="202">Análise na fila (ou reaproveitada, se o mesmo pedido já foi analisado)</response>
    /// <response code="400">Arquivo inválido, instrução vazia ou limite mensal atingido</response>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    [ProducesResponseType(typeof(CreateBudgetAnalysisResult), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromForm] List<IFormFile> files,
        [FromForm] string instruction,
        [FromHeader(Name = "X-Operational-Unit-Id")] Guid operationalUnitId,
        CancellationToken cancellationToken)
    {
        var uploads = new List<BudgetAnalysisUpload>();
        foreach (var file in files.Where(f => f.Length > 0))
        {
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms, cancellationToken);
            uploads.Add(new BudgetAnalysisUpload(Path.GetFileName(file.FileName), file.ContentType ?? string.Empty, ms.ToArray()));
        }

        var result = await _createHandler.HandleAsync(
            new CreateBudgetAnalysisCommand(BusinessId(), operationalUnitId, UserId(), instruction ?? string.Empty, uploads),
            cancellationToken);
        return AcceptedAtAction(nameof(Get), new { id = result.Id }, result);
    }

    /// <summary>Status da análise e, quando concluída, o orçamento sugerido com a explicação da IA.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GetBudgetAnalysisResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
        => Ok(await _getHandler.HandleAsync(new GetBudgetAnalysisQuery(id, BusinessId()), cancellationToken));

    private Guid BusinessId() => Guid.Parse(User.FindFirstValue("business_id")!);

    private Guid? UserId()
        => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? id : null;
}
