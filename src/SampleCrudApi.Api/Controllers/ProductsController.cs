using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SampleCrudApi.Application.Commands.CreateProduct;
using SampleCrudApi.Application.Commands.DeleteProduct;
using SampleCrudApi.Application.Commands.UpdateProduct;
using SampleCrudApi.Application.DTOs;
using SampleCrudApi.Application.Queries.GetAllProducts;
using SampleCrudApi.Application.Queries.GetProductById;

namespace SampleCrudApi.Api.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public sealed class ProductsController(IMediator mediator) : ControllerBase
{
    /// <summary>Returns a paginated list of products.</summary>
    [HttpGet]
    [EnableRateLimiting("read-policy")]
    [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetAllProductsQuery(page, pageSize), cancellationToken);
        return Ok(result);
    }

    /// <summary>Returns a single product by ID.</summary>
    [HttpGet("{id:guid}")]
    [EnableRateLimiting("read-policy")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetProductByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    /// <summary>Creates a new product.</summary>
    [HttpPost]
    [EnableRateLimiting("write-policy")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        var newId = await mediator.Send(command, cancellationToken);

        // Fetch the created product to return the full resource in the response body.
        var product = await mediator.Send(new GetProductByIdQuery(newId), cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = newId }, product);
    }

    /// <summary>Replaces an existing product.</summary>
    [HttpPut("{id:guid}")]
    [EnableRateLimiting("write-policy")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        [FromRoute] Guid id,
        [FromBody] UpdateProductCommand command,
        CancellationToken cancellationToken = default)
    {
        // Ensure route id matches body; guards against accidental ID mismatches.
        if (id != command.Id)
            return BadRequest(new { message = "Route id does not match command Id." });

        var result = await mediator.Send(command, cancellationToken);
        return Ok(result);
    }

    /// <summary>Soft-deletes a product.</summary>
    [HttpDelete("{id:guid}")]
    [EnableRateLimiting("write-policy")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        await mediator.Send(new DeleteProductCommand(id), cancellationToken);
        return NoContent();
    }
}
