using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using ArkaPro.Order.Application.Interfaces;

namespace ArkaPro.Order.Api.Middleware;

/// <summary>
/// Orçamento é um módulo (module.budget), como o Financeiro: sem ele para a organização, as telas
/// de orçamentos, serviços, categorias e análises com IA respondem 403 { type: "module_disabled" }.
/// Rotas públicas (link do orçamento enviado ao cliente) são anônimas e não passam por aqui.
/// A consulta vem do mesmo cache do IFeatureGate (60 s); painel fora → libera (fail-open).
/// </summary>
public class BudgetModuleMiddleware
{
    private static readonly string[] GuardedPrefixes =
    [
        "/api/budgets", "/api/budget-sections", "/api/budget-settings", "/api/budget-analyses",
        "/api/categories", "/api/services",
    ];

    private readonly RequestDelegate _next;

    public BudgetModuleMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IFeatureGate features)
    {
        if (MustCheck(context, out var businessId)
            && !await features.IsEnabledAsync(businessId, FeatureKeys.BudgetModule, context.RequestAborted))
        {
            context.Response.StatusCode  = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                type = "module_disabled", module = FeatureKeys.BudgetModule, status = 403,
                title = "O módulo Orçamento não está liberado para a sua organização.",
            }, JsonSerializerOptions.Web), context.RequestAborted);
            return;
        }
        await _next(context);
    }

    private static bool MustCheck(HttpContext context, out Guid businessId)
    {
        businessId = Guid.Empty;
        if (context.User.Identity?.IsAuthenticated != true) return false;
        if (context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null) return false;

        var path = context.Request.Path;
        if (!GuardedPrefixes.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase))) return false;
        if (path.StartsWithSegments("/api/budgets/public", StringComparison.OrdinalIgnoreCase)) return false;

        return Guid.TryParse(context.User.FindFirstValue("business_id"), out businessId);
    }
}
