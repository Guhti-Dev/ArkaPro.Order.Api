using Microsoft.AspNetCore.Mvc;
using ArkaPro.Order.Api.Security;
using ArkaPro.Order.Infrastructure.Internal;

namespace ArkaPro.Order.Api.Controllers.Internal;

/// <summary>Só o Business: exclusão (ou prévia) dos orçamentos e do catálogo de uma empresa.</summary>
[ApiController]
[Route("internal")]
[InternalApiKey(ConfigKey = "Business:InboundApiKey")]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalOrderController : ControllerBase
{
    private readonly OrderPurge _purge;

    public InternalOrderController(OrderPurge purge) => _purge = purge;

    [HttpPost("purge")]
    public async Task<PurgeResult> Purge([FromBody] PurgeRequest request, CancellationToken ct) =>
        await _purge.RunAsync(request, ct);
}
