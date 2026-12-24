using Microsoft.AspNetCore.Mvc;
using ArkaPro.Order.Api.Security;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Interfaces;

namespace ArkaPro.Order.Api.Controllers.Internal;

/// <summary>Serviço do catálogo da unidade (com preço).</summary>
public sealed record AiCatalogService(Guid Id, string Name, string? Category, string Unit, string? Description, decimal Price);

public sealed record AiBudgetContext(List<AiCatalogService> Services, bool UseSections, string SectionLabel);

/// <summary>
/// Dados que a API de IA (arkapro-ia-api) busca para processar: o contexto de cada fluxo e os
/// arquivos que o usuário enviou (o R2 continua sendo deste backend). Rede interna + Ia:ApiKey.
/// </summary>
[ApiController]
[Route("api/internal/ai")]
[InternalApiKey(ConfigKey = "Ia:ApiKey")]
[ApiExplorerSettings(IgnoreApi = true)]
public class InternalAiController : ControllerBase
{
    private readonly IServiceRepository _services;
    private readonly IBudgetSettingsRepository _settings;
    private readonly IStorageService _storage;

    public InternalAiController(IServiceRepository services, IBudgetSettingsRepository settings, IStorageService storage)
    {
        _services = services;
        _settings = settings;
        _storage  = storage;
    }

    /// <summary>Catálogo de serviços da unidade (com preço) e a organização dos orçamentos da empresa.</summary>
    [HttpGet("budget-context")]
    public async Task<IActionResult> BudgetContext([FromQuery] Guid businessId, [FromQuery] Guid operationalUnitId, CancellationToken ct)
    {
        var catalog = await _services.GetByOperationalUnitAsync(operationalUnitId, businessId, ct);
        var settings = await _settings.GetSettingsAsync(businessId, ct);
        return Ok(new AiBudgetContext(
            catalog.Select(s => new AiCatalogService(
                s.Id, s.Name, s.Category?.Name, s.UnitOfMeasure?.Symbol ?? "un", s.Description, s.Price)).ToList(),
            settings?.UseSections ?? false,
            settings?.SectionLabel ?? BudgetSettings.DefaultSectionLabel));
    }

    /// <summary>Arquivo enviado para análise (só da pasta de análises da própria empresa).</summary>
    [HttpGet("files")]
    public async Task<IActionResult> File([FromQuery] Guid businessId, [FromQuery] string key, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Contains("..")
            || !key.StartsWith($"Empresa-{businessId}/Analises/", StringComparison.Ordinal))
            return NotFound();

        var obj = await _storage.OpenReadAsync(key, ct);
        if (obj is null) return NotFound();
        return File(obj.Content, obj.ContentType);
    }
}
