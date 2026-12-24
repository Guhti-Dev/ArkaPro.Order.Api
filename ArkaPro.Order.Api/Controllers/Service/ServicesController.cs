using ArkaPro.Order.Api.Controllers;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Order.Application.UseCases.Services.CreateService.Contracts;
using ArkaPro.Order.Application.UseCases.Services.CreateService.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.DeactivateService.Contracts;
using ArkaPro.Order.Application.UseCases.Services.DeactivateService.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.GetServiceById.Contracts;
using ArkaPro.Order.Application.UseCases.Services.GetServiceById.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.GetServices.Contracts;
using ArkaPro.Order.Application.UseCases.Services.GetServices.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.UpdateService.Contracts;
using ArkaPro.Order.Application.UseCases.Services.UpdateService.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.UploadServiceImage.Contracts;
using ArkaPro.Order.Application.UseCases.Services.UploadServiceImage.Interfaces;
using ArkaPro.Order.Application.UseCases.Services.RemoveServiceImage.Contracts;
using ArkaPro.Order.Application.UseCases.Services.RemoveServiceImage.Interfaces;

namespace ArkaPro.Order.Api.Controllers.Service;

[ApiController]
[Route("api/services")]
[Produces("application/json")]
[Authorize]
public class ServicesController : ControllerBase
{
    private readonly ICreateServiceHandler _createHandler;
    private readonly IGetServicesHandler _getHandler;
    private readonly IGetServiceByIdHandler _getByIdHandler;
    private readonly IUpdateServiceHandler _updateHandler;
    private readonly IDeactivateServiceHandler _deactivateHandler;
    private readonly IUploadServiceImageHandler _uploadImageHandler;
    private readonly IRemoveServiceImageHandler _removeImageHandler;

    /// <summary>Limite da imagem do serviço (o front já reduz a foto antes de enviar).</summary>
    private const int MaxImageBytes = 5 * 1024 * 1024;

    public ServicesController(
        ICreateServiceHandler createHandler,
        IGetServicesHandler getHandler,
        IGetServiceByIdHandler getByIdHandler,
        IUpdateServiceHandler updateHandler,
        IDeactivateServiceHandler deactivateHandler,
        IUploadServiceImageHandler uploadImageHandler,
        IRemoveServiceImageHandler removeImageHandler)
    {
        _createHandler = createHandler;
        _getHandler = getHandler;
        _getByIdHandler = getByIdHandler;
        _updateHandler = updateHandler;
        _deactivateHandler = deactivateHandler;
        _uploadImageHandler = uploadImageHandler;
        _removeImageHandler = removeImageHandler;
    }

    /// <summary>Cria um novo serviço. Informe categoryId OU newCategory, não ambos.</summary>
    /// <response code="201">Serviço criado com sucesso</response>
    [HttpPost]
    [ProducesResponseType(typeof(CreateServiceResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        [FromBody] CreateServiceBody body,
        [FromHeader(Name = "X-Operational-Unit-Id")] Guid operationalUnitId,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _createHandler.HandleAsync(
            new CreateServiceCommand(operationalUnitId, businessId, body.CategoryId, body.NewCategory, body.UnitOfMeasureId, body.Name, body.Description, body.Price, body.EstimatedDuration),
            cancellationToken);
        return Created($"/api/services/{result.Id}", result);
    }

    /// <summary>Lista todos os serviços da unidade operacional</summary>
    /// <response code="200">Lista retornada com sucesso</response>
    [HttpGet]
    [ProducesResponseType(typeof(GetServicesResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromHeader(Name = "X-Operational-Unit-Id")] Guid operationalUnitId,
        [FromQuery] ListQueryParams list,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _getHandler.HandleAsync(new GetServicesQuery(operationalUnitId, businessId, list.ToFilter()), cancellationToken);
        return Ok(result);
    }

    /// <summary>Retorna todos os dados de um serviço pelo ID</summary>
    /// <response code="200">Dados retornados com sucesso</response>
    /// <response code="404">Serviço não encontrado</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GetServiceByIdResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _getByIdHandler.HandleAsync(new GetServiceByIdQuery(id, businessId), cancellationToken);
        return Ok(result);
    }

    /// <summary>Atualiza os dados de um serviço</summary>
    /// <response code="204">Serviço atualizado com sucesso</response>
    /// <response code="404">Serviço não encontrado</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateServiceBody body, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _updateHandler.HandleAsync(
            new UpdateServiceCommand(id, businessId, body.CategoryId, body.UnitOfMeasureId, body.Name, body.Description, body.Price, body.EstimatedDuration),
            cancellationToken);
        return NoContent();
    }

    /// <summary>Envia (ou troca) a imagem ilustrativa do serviço, exibida nos orçamentos</summary>
    /// <response code="200">Imagem salva; retorna a URL</response>
    /// <response code="400">Arquivo ausente, grande demais ou em formato não suportado</response>
    /// <response code="404">Serviço não encontrado</response>
    [HttpPost("{id:guid}/image")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxImageBytes + 64 * 1024)]
    [ProducesResponseType(typeof(UploadServiceImageResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UploadImage(Guid id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest("Nenhum arquivo enviado.");
        if (file.Length > MaxImageBytes)
            return BadRequest("Imagem muito grande. Máximo: 5MB.");

        // O formato é validado pelo conteúdo real do arquivo no handler (não pelo Content-Type).
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await using var stream = file.OpenReadStream();
        var result = await _uploadImageHandler.HandleAsync(
            new UploadServiceImageCommand(id, businessId, stream), cancellationToken);
        return Ok(result);
    }

    /// <summary>Remove a imagem do serviço</summary>
    /// <response code="204">Imagem removida (ou o serviço já não tinha imagem)</response>
    /// <response code="404">Serviço não encontrado</response>
    [HttpDelete("{id:guid}/image")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveImage(Guid id, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _removeImageHandler.HandleAsync(new RemoveServiceImageCommand(id, businessId), cancellationToken);
        return NoContent();
    }

    /// <summary>Desativa um serviço (soft delete)</summary>
    /// <response code="204">Serviço desativado com sucesso</response>
    /// <response code="404">Serviço não encontrado</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _deactivateHandler.HandleAsync(new DeactivateServiceCommand(id, businessId), cancellationToken);
        return NoContent();
    }
}
