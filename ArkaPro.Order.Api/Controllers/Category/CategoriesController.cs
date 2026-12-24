using ArkaPro.Order.Api.Controllers;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ArkaPro.Order.Application.UseCases.Categories.CreateCategory.Contracts;
using ArkaPro.Order.Application.UseCases.Categories.CreateCategory.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.DeleteCategory.Contracts;
using ArkaPro.Order.Application.UseCases.Categories.DeleteCategory.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.GetCategories.Contracts;
using ArkaPro.Order.Application.UseCases.Categories.GetCategories.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.GetCategoryById.Contracts;
using ArkaPro.Order.Application.UseCases.Categories.GetCategoryById.Interfaces;
using ArkaPro.Order.Application.UseCases.Categories.UpdateCategory.Contracts;
using ArkaPro.Order.Application.UseCases.Categories.UpdateCategory.Interfaces;

namespace ArkaPro.Order.Api.Controllers.Category;

[ApiController]
[Route("api/categories")]
[Produces("application/json")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private readonly ICreateCategoryHandler _createHandler;
    private readonly IGetCategoriesHandler _getHandler;
    private readonly IGetCategoryByIdHandler _getByIdHandler;
    private readonly IUpdateCategoryHandler _updateHandler;
    private readonly IDeleteCategoryHandler _deleteHandler;

    public CategoriesController(
        ICreateCategoryHandler createHandler,
        IGetCategoriesHandler getHandler,
        IGetCategoryByIdHandler getByIdHandler,
        IUpdateCategoryHandler updateHandler,
        IDeleteCategoryHandler deleteHandler)
    {
        _createHandler = createHandler;
        _getHandler = getHandler;
        _getByIdHandler = getByIdHandler;
        _updateHandler = updateHandler;
        _deleteHandler = deleteHandler;
    }

    /// <summary>Cria uma nova categoria na unidade operacional</summary>
    /// <response code="201">Categoria criada com sucesso</response>
    [HttpPost]
    [ProducesResponseType(typeof(CreateCategoryResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(object), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(object), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        [FromBody] CreateCategoryBody body,
        [FromHeader(Name = "X-Operational-Unit-Id")] Guid operationalUnitId,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _createHandler.HandleAsync(
            new CreateCategoryCommand(operationalUnitId, businessId, body.Name, body.Description, body.Color),
            cancellationToken);
        return Created($"/api/categories/{result.Id}", result);
    }

    /// <summary>Lista todas as categorias da unidade operacional</summary>
    /// <response code="200">Lista retornada com sucesso</response>
    [HttpGet]
    [ProducesResponseType(typeof(GetCategoriesResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromHeader(Name = "X-Operational-Unit-Id")] Guid operationalUnitId,
        [FromQuery] ListQueryParams list,
        CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _getHandler.HandleAsync(new GetCategoriesQuery(operationalUnitId, businessId, list.ToFilter()), cancellationToken);
        return Ok(result);
    }

    /// <summary>Retorna os dados de uma categoria pelo ID</summary>
    /// <response code="200">Dados retornados com sucesso</response>
    /// <response code="404">Categoria não encontrada</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GetCategoryByIdResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        var result = await _getByIdHandler.HandleAsync(new GetCategoryByIdQuery(id, businessId), cancellationToken);
        return Ok(result);
    }

    /// <summary>Atualiza uma categoria</summary>
    /// <response code="204">Categoria atualizada com sucesso</response>
    /// <response code="404">Categoria não encontrada</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCategoryBody body, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _updateHandler.HandleAsync(new UpdateCategoryCommand(id, businessId, body.Name, body.Description, body.Color, body.Status), cancellationToken);
        return NoContent();
    }

    /// <summary>Inativa uma categoria (soft delete)</summary>
    /// <response code="204">Categoria inativada com sucesso</response>
    /// <response code="404">Categoria não encontrada</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(object), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var businessId = Guid.Parse(User.FindFirstValue("business_id")!);
        await _deleteHandler.HandleAsync(new DeleteCategoryCommand(id, businessId), cancellationToken);
        return NoContent();
    }
}
