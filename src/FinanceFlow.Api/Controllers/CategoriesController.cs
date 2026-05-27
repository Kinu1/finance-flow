using FinanceFlow.Application.Common;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Application.Features.Categories;
using FinanceFlow.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceFlow.Api.Controllers;

[Authorize]
[Route("api/v1/categories")]
public sealed class CategoriesController : ApiControllerBase
{
    private readonly ISender _sender;

    public CategoriesController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<CategoryDto>>> GetAll(
        [FromQuery] TransactionType? type,
        [FromQuery] int page,
        [FromQuery] int pageSize,
        CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new GetCategoriesQuery(type, page == 0 ? 1 : page, pageSize == 0 ? 20 : pageSize), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new GetCategoryByIdQuery(id), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create(CategoryRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new CreateCategoryCommand(request.Name, request.Type, request.Description), cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            return FromResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CategoryDto>> Update(Guid id, CategoryRequest request, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new UpdateCategoryCommand(id, request.Name, request.Type, request.Description), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new DeleteCategoryCommand(id), cancellationToken));
}

public sealed record CategoryRequest(string Name, TransactionType Type, string? Description);
