using FinanceFlow.Application.Common;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Application.Features.FinancialAccounts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceFlow.Api.Controllers;

[Authorize]
[Route("api/v1/financial-accounts")]
public sealed class FinancialAccountsController : ApiControllerBase
{
    private readonly ISender _sender;

    public FinancialAccountsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<FinancialAccountDto>>> GetAll(
        [FromQuery] int page,
        [FromQuery] int pageSize,
        CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new GetFinancialAccountsQuery(page == 0 ? 1 : page, pageSize == 0 ? 20 : pageSize), cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FinancialAccountDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new GetFinancialAccountByIdQuery(id), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<FinancialAccountDto>> Create(FinancialAccountRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new CreateFinancialAccountCommand(request.Name, request.BankName, request.OpeningBalance), cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            return FromResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<FinancialAccountDto>> Update(Guid id, UpdateFinancialAccountRequest request, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new UpdateFinancialAccountCommand(id, request.Name, request.BankName), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new DeleteFinancialAccountCommand(id), cancellationToken));
}

public sealed record FinancialAccountRequest(string Name, string? BankName, decimal OpeningBalance);
public sealed record UpdateFinancialAccountRequest(string Name, string? BankName);
