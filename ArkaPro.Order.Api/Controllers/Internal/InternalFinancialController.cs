using Microsoft.AspNetCore.Mvc;
using ArkaPro.Order.Api.Security;
using ArkaPro.Order.Infrastructure.Internal;

namespace ArkaPro.Order.Api.Controllers.Internal;

/// <summary>
/// Só o Financial (chave Financial:InboundApiKey = App__ApiKey de lá): importação dos orçamentos
/// fechados antes de a organização ter o módulo Financeiro.
/// </summary>
[ApiController]
[Route("internal/financial/businesses/{businessId:guid}")]
[InternalApiKey(ConfigKey = "Financial:InboundApiKey")]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalFinancialController : ControllerBase
{
    private readonly FinancialImport _import;

    public InternalFinancialController(FinancialImport import) => _import = import;

    [HttpGet("closed-budgets")]
    public async Task<List<Guid>> ClosedBudgets(Guid businessId, CancellationToken ct) =>
        await _import.ClosedBudgetsAsync(businessId, ct);

    [HttpPost("resync")]
    public async Task<ResyncResult> Resync(Guid businessId, [FromBody] ResyncRequest request, CancellationToken ct) =>
        await _import.ResyncAsync(businessId, request.PublicIds ?? [], ct);
}
