using ArkaPro.Order.Api.Controllers;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.CreateBudget.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetById.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgets.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgets.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetDashboardSummary.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.GetDashboardSummary.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetReportsData.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.GetReportsData.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.DeleteBudget.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.DeleteBudget.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudget.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudget.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetPublicStatus.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetPublicStatus.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetPublicPreflight.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.GetBudgetPublicPreflight.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetStatus.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.UpdateBudgetStatus.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.SendBudgetByEmail.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.SendBudgetByEmail.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.ResendBudgetSecureCode.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.ResendBudgetSecureCode.Interfaces;
using ArkaPro.Order.Application.UseCases.Budgets.CalculateBudgetDistance.Contracts;
using ArkaPro.Order.Application.UseCases.Budgets.CalculateBudgetDistance.Interfaces;
using ArkaPro.Order.Application.Interfaces;
using ArkaPro.Order.Domain.Entity.Budget;
using ArkaPro.Order.Domain.Exceptions;

namespace ArkaPro.Order.Api.Controllers.Budget;

[ApiController]
[Route("api/budgets")]
[Produces("application/json")]
[Authorize]
public class BudgetsController : ControllerBase
{
    private readonly ICreateBudgetHandler _createHandler;
    private readonly IGetBudgetsHandler _getHandler;
    private readonly IGetBudgetByIdHandler _getByIdHandler;
    private readonly IUpdateBudgetHandler _updateHandler;
    private readonly IUpdateBudgetPublicStatusHandler _updatePublicStatusHandler;
    private readonly IGetBudgetPublicPreflightHandler _preflightHandler;
    private readonly IUpdateBudgetStatusHandler _updateStatusHandler;
    private readonly ISendBudgetByEmailHandler _sendByEmailHandler;
    private readonly IResendBudgetSecureCodeHandler _resendSecureCodeHandler;
    private readonly ICalculateBudgetDistanceHandler _calcDistanceHandler;
    private readonly IDeleteBudgetHandler _deleteHandler;
    private readonly IGetDashboardSummaryHandler _dashboardHandler;
    private readonly IGetReportsDataHandler _reportsHandler;

    public BudgetsController(
        ICreateBudgetHandler createHandler,
        IGetBudgetsHandler getHandler,
        IGetBudgetByIdHandler getByIdHandler,
        IUpdateBudgetHandler updateHandler,
        IUpdateBudgetPublicStatusHandler updatePublicStatusHandler,
        IGetBudgetPublicPreflightHandler preflightHandler,
        IUpdateBudgetStatusHandler updateStatusHandler,
        ISendBudgetByEmailHandler sendByEmailHandler,
        IResendBudgetSecureCodeHandler resendSecureCodeHandler,
        ICalculateBudgetDistanceHandler calcDistanceHandler,
        IDeleteBudgetHandler deleteHandler,
        IGetDashboardSummaryHandler dashboardHandler,
        IGetReportsDataHandler reportsHandler)
    {
        _createHandler    = createHandler;
        _getHandler       = getHandler;
        _getByIdHandler   = getByIdHandler;
        _updateHandler              = updateHandler;
        _updatePublicStatusHandler  = updatePublicStatusHandler;
        _preflightHandler           = preflightHandler;
        _updateStatusHandler        = updateStatusHandler;
        _sendByEmailHandler         = sendByEmailHandler;
        _resendSecureCodeHandler    = resendSecureCodeHandler;
        _calcDistanceHandler        = calcDistanceHandler;
        _deleteHandler              = deleteHandler;
        _dashboardHandler = dashboardHandler;
        _reportsHandler   = reportsHandler;
    }

    /// <summary>Cria um novo orçamento com itens e materiais em uma única transação</summary>
    /// <response code="201">Orçamento criado com sucesso</response>
    [HttpPost]
    [ProducesResponseType(typeof(CreateBudgetResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Create(
        [FromBody] CreateBudgetBody body,
        [FromHeader(Name = "X-Operational-Unit-Id")] Guid operationalUnitId,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);

        BudgetStatus? initialStatus = body.Status?.ToLowerInvariant() switch
        {
            "pending" => BudgetStatus.Pending,
            "draft"   => BudgetStatus.Draft,
            _         => null
        };

        var command = new CreateBudgetCommand(
            operationalUnitId,
            businessId,
            body.ClientId,
            body.IssueDate,
            body.ValidUntil,
            body.DiscountAmount,
            body.AdditionalAmount,
            body.Description,
            initialStatus,
            body.Items.Select((i, idx) => new CreateBudgetItemDto(
                i.ServiceId,
                i.Quantity,
                i.DiscountAmount,
                i.AdditionalAmount,
                i.Description,
                i.Materials.Select(m => new CreateBudgetItemMaterialDto(
                    m.MaterialId,
                    m.Name,
                    m.UnitPrice,
                    m.Quantity,
                    m.MaterialSourceType)).ToList(),
                i.SortOrder > 0 ? i.SortOrder : idx,
                i.UnitPrice,
                i.SectionName
            )).ToList(),
            body.TotalMaterialCost,
            body.MaterialCostPassedThrough,
            body.ShowAdditionalAmount,
            body.ShowMaterialValues,
            body.EnableLinkApproval,
            body.ServiceAtClientAddress,
            body.ServiceAddress,
            body.ServiceDistanceKm,
            body.Terms,
            body.AdditionalPercent);

        var result = await _createHandler.HandleAsync(command, cancellationToken);
        return Created($"/api/budgets/{result.Id}", result);
    }

    /// <summary>Retorna dados agregados para relatórios</summary>
    [HttpGet("reports")]
    [ProducesResponseType(typeof(GetReportsDataResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReports(
        [FromHeader(Name = "X-Operational-Unit-Id")] Guid operationalUnitId,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _reportsHandler.HandleAsync(
            new GetReportsDataQuery(operationalUnitId, businessId), cancellationToken);
        return Ok(result);
    }

    /// <summary>Retorna os dados do dashboard de orçamentos</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(GetDashboardSummaryResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(
        [FromHeader(Name = "X-Operational-Unit-Id")] Guid operationalUnitId,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _dashboardHandler.HandleAsync(
            new GetDashboardSummaryQuery(operationalUnitId, businessId), cancellationToken);
        return Ok(result);
    }

    /// <summary>Lista todos os orçamentos da unidade operacional</summary>
    [HttpGet]
    [ProducesResponseType(typeof(GetBudgetsResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromHeader(Name = "X-Operational-Unit-Id")] Guid operationalUnitId,
        [FromQuery] ListQueryParams list,
        [FromQuery(Name = "status")] string? status,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _getHandler.HandleAsync(
            new GetBudgetsQuery(operationalUnitId, businessId, list.ToFilter(), status), cancellationToken);
        return Ok(result);
    }

    /// <summary>Retorna os dados completos de um orçamento pelo ID</summary>
    /// <response code="404">Orçamento não encontrado</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GetBudgetByIdResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _getByIdHandler.HandleAsync(
            new GetBudgetByIdQuery(id, businessId), cancellationToken);
        return Ok(result);
    }

    /// <summary>Atualiza um orçamento existente (apenas Draft ou Pending). Retorna o id do novo orçamento criado (a edição cria uma nova versão e marca a anterior como Superseded).</summary>
    /// <response code="200">Orçamento atualizado; retorna o id da nova versão</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(UpdateBudgetResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateBudgetBody body,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);

        var command = new UpdateBudgetCommand(
            id,
            businessId,
            body.ClientId,
            body.IssueDate,
            body.ValidUntil,
            body.DiscountAmount,
            body.AdditionalAmount,
            body.Description,
            body.Items.Select((i, idx) => new UpdateBudgetItemDto(
                i.ServiceId,
                i.Quantity,
                i.DiscountAmount,
                i.AdditionalAmount,
                i.Description,
                i.Materials.Select(m => new UpdateBudgetItemMaterialDto(
                    m.MaterialId,
                    m.Name,
                    m.UnitPrice,
                    m.Quantity,
                    m.MaterialSourceType)).ToList(),
                i.SortOrder > 0 ? i.SortOrder : idx,
                i.UnitPrice,
                i.SectionName
            )).ToList(),
            body.TotalMaterialCost,
            body.MaterialCostPassedThrough,
            body.ShowAdditionalAmount,
            body.ShowMaterialValues,
            body.EnableLinkApproval,
            body.ServiceAtClientAddress,
            body.ServiceAddress,
            body.ServiceDistanceKm,
            body.Terms,
            body.AdditionalPercent);

        var result = await _updateHandler.HandleAsync(command, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Aprova ou recusa um orçamento pendente — fluxo do prestador autenticado.
    /// Só funciona quando EnableLinkApproval=false (orçamentos com aprovação
    /// online ativa só podem ser respondidos pelo cliente via link público).
    /// </summary>
    /// <response code="204">Status atualizado</response>
    /// <response code="400">Transição inválida (status atual diferente de Pending, aprovação online ativa, etc.)</response>
    /// <response code="404">Orçamento não encontrado</response>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateBudgetStatusBody body,
        CancellationToken cancellationToken)
    {
        var status = body.Status?.ToLowerInvariant() switch
        {
            "approved" => BudgetStatus.Approved,
            "rejected" => BudgetStatus.Rejected,
            _ => throw new DomainException("Status inválido. Use 'Approved' ou 'Rejected'."),
        };

        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _updateStatusHandler.HandleAsync(
            new UpdateBudgetStatusCommand(id, businessId, status), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Envia o PDF do orçamento por e-mail para o cliente. O PDF é gerado no
    /// frontend (mesmo motor jsPDF da visualização) e enviado em base64 — o
    /// envio sai pela arkapro-notification-api (template "budget-share").
    /// </summary>
    /// <response code="200">Email enviado (ou na fila de reenvio: queued=true), retorna o destinatário usado</response>
    /// <response code="400">Email ausente / PDF inválido / e-mail recusado / serviço de e-mail indisponível</response>
    /// <response code="404">Orçamento não encontrado</response>
    [HttpPost("{id:guid}/send-by-email")]
    // 50 MB. O PDF vai serializado em base64 dentro de JSON — base64 infla ~33%,
    // então um PDF de ~35 MB ainda cabe. Default do Kestrel é 30 MB, o que
    // estourava com PDFs maiores (logo grande + muitos itens).
    [RequestSizeLimit(50 * 1024 * 1024)]
    [ProducesResponseType(typeof(SendBudgetByEmailResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SendByEmail(
        Guid id,
        [FromBody] SendBudgetByEmailBody body,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _sendByEmailHandler.HandleAsync(
            new SendBudgetByEmailCommand(
                BudgetId:       id,
                BusinessId:     businessId,
                RecipientEmail: body.RecipientEmail,
                PdfBase64:      body.PdfBase64,
                FileName:       body.FileName,
                CustomMessage:  body.CustomMessage),
            cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Calcula a distância rodoviária entre o endereço da empresa (origem) e o
    /// endereço de serviço (destino). Usado pelo front durante a criação/edição
    /// do orçamento — o valor retornado deve ser enviado no payload de save para
    /// ser persistido em <c>ServiceDistanceKm</c>.
    /// </summary>
    /// <response code="200">Cálculo concluído. <c>distanceKm=null</c> indica que não foi possível calcular — ver <c>reason</c>.</response>
    [HttpPost("calculate-distance")]
    [ProducesResponseType(typeof(CalculateBudgetDistanceResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> CalculateDistance(
        [FromBody] CalculateBudgetDistanceBody body,
        [FromHeader(Name = "X-Operational-Unit-Id")] Guid operationalUnitId,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _calcDistanceHandler.HandleAsync(
            new CalculateBudgetDistanceCommand(
                operationalUnitId, businessId, body.ClientId,
                body.ServiceAtClientAddress, body.ServiceAddress),
            cancellationToken);
        return Ok(result);
    }

    /// <summary>Exclui (inativa) um orçamento pelo ID</summary>
    /// <response code="204">Orçamento excluído com sucesso</response>
    /// <response code="404">Orçamento não encontrado</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _deleteHandler.HandleAsync(new DeleteBudgetCommand(id, businessId), cancellationToken);
        return NoContent();
    }

    /// <summary>Preflight do link público — diz se o orçamento existe e se exige código de segurança antes de abrir os dados.</summary>
    [HttpGet("public/{id:guid}/preflight")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(GetBudgetPublicPreflightResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPublicPreflight(Guid id, CancellationToken cancellationToken)
    {
        var result = await _preflightHandler.HandleAsync(
            new GetBudgetPublicPreflightQuery(id), cancellationToken);
        return Ok(result);
    }

    /// <summary>Reenvia o código de segurança atual do orçamento para o e-mail do cliente. Endpoint anônimo — usado pelo botão "reenviar código" na tela de acesso protegido.</summary>
    /// <response code="200">Reenvio concluído; retorna se foi enviado e o e-mail mascarado</response>
    [HttpPost("public/{id:guid}/resend-code")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ResendBudgetSecureCodeResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> ResendPublicSecureCode(Guid id, CancellationToken cancellationToken)
    {
        var result = await _resendSecureCodeHandler.HandleAsync(
            new ResendBudgetSecureCodeCommand(id), cancellationToken);
        return Ok(result);
    }

    /// <summary>Retorna dados públicos de um orçamento para aprovação pelo cliente (sem autenticação). Quando o orçamento exige código, o header X-Secure-Code precisa estar presente.</summary>
    /// <response code="401">Código de segurança ausente ou inválido</response>
    /// <response code="404">Orçamento não encontrado</response>
    [HttpGet("public/{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(GetBudgetByIdResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPublic(
        Guid id,
        [FromHeader(Name = "X-Secure-Code")] string? secureCode,
        CancellationToken cancellationToken)
    {
        var result = await _getByIdHandler.HandleAsync(
            new GetBudgetByIdQuery(id, UsePublicId: true, SecureCode: secureCode), cancellationToken);
        return Ok(result);
    }

    /// <summary>Permite que o cliente aprove ou recuse o orçamento pelo link público.</summary>
    /// <response code="204">Status atualizado</response>
    /// <response code="400">Transição de status inválida</response>
    /// <response code="401">Código de segurança ausente ou inválido</response>
    /// <response code="404">Orçamento não encontrado</response>
    [HttpPatch("public/{id:guid}/status")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdatePublicStatus(
        Guid id,
        [FromBody] UpdateBudgetPublicStatusBody body,
        CancellationToken cancellationToken)
    {
        var status = body.Status?.ToLowerInvariant() switch
        {
            "approved" => BudgetStatus.Approved,
            "rejected" => BudgetStatus.Rejected,
            _ => throw new DomainException("Status inválido. Use 'Approved' ou 'Rejected'."),
        };

        await _updatePublicStatusHandler.HandleAsync(
            new UpdateBudgetPublicStatusCommand(id, status, body.SecureCode),
            cancellationToken);
        return NoContent();
    }
}
