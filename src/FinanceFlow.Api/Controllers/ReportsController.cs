using System.Text;
using FinanceFlow.Application.Features.Transactions;
using FinanceFlow.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceFlow.Api.Controllers;

[Authorize]
[Route("api/v1/reports")]
public sealed class ReportsController : ApiControllerBase
{
    private readonly ISender _sender;

    public ReportsController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet("transactions.csv")]
    public async Task<IActionResult> TransactionsCsv(
        [FromQuery] TransactionType? type,
        [FromQuery] TransactionStatus? status,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(new TransactionsCsvQuery(type, status), cancellationToken);
        if (result.IsFailure || result.Value is null)
        {
            return ToProblem(result.Error);
        }

        return File(Encoding.UTF8.GetBytes(result.Value), "text/csv", "transactions.csv");
    }
}
