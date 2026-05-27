using FinanceFlow.Application.Common;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Application.Features.Transactions;
using FinanceFlow.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceFlow.Api.Controllers;

[Authorize]
[Route("api/v1/transactions")]
public sealed class TransactionsController : ApiControllerBase
{
    private readonly ISender _sender;

    public TransactionsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<TransactionDto>>> GetAll(
        [FromQuery] TransactionType? type,
        [FromQuery] TransactionStatus? status,
        [FromQuery] DateOnly? dueFrom,
        [FromQuery] DateOnly? dueTo,
        [FromQuery] Guid? categoryId,
        [FromQuery] Guid? financialAccountId,
        [FromQuery] int page,
        [FromQuery] int pageSize,
        CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(
            new GetTransactionsQuery(type, status, dueFrom, dueTo, categoryId, financialAccountId, page == 0 ? 1 : page, pageSize == 0 ? 20 : pageSize),
            cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TransactionDto>> GetById(Guid id, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new GetTransactionByIdQuery(id), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<TransactionDto>> Create(TransactionRequest request, CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new CreateTransactionCommand(
            request.Description,
            request.Amount,
            request.Type,
            request.DueDate,
            request.CategoryId,
            request.FinancialAccountId,
            request.PaidAt), cancellationToken);

        if (result.IsFailure || result.Value is null)
        {
            return FromResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TransactionDto>> Update(Guid id, UpdateTransactionRequest request, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new UpdateTransactionCommand(
            id,
            request.Description,
            request.Amount,
            request.Type,
            request.Status,
            request.DueDate,
            request.CategoryId,
            request.FinancialAccountId,
            request.PaidAt), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new DeleteTransactionCommand(id), cancellationToken));
}

public sealed record TransactionRequest(
    string Description,
    decimal Amount,
    TransactionType Type,
    DateOnly DueDate,
    Guid CategoryId,
    Guid FinancialAccountId,
    DateOnly? PaidAt);

public sealed record UpdateTransactionRequest(
    string Description,
    decimal Amount,
    TransactionType Type,
    TransactionStatus Status,
    DateOnly DueDate,
    Guid CategoryId,
    Guid FinancialAccountId,
    DateOnly? PaidAt);
