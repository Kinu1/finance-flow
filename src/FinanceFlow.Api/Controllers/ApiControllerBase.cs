using System.Security.Claims;
using FinanceFlow.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace FinanceFlow.Api.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<T> FromResult<T>(Result<T> result)
    {
        if (result.IsSuccess && result.Value is not null)
        {
            return Ok(result.Value);
        }

        return ToProblem(result.Error);
    }

    protected ActionResult FromResult(Result result)
    {
        if (result.IsSuccess)
        {
            return NoContent();
        }

        return ToProblem(result.Error);
    }

    protected Guid CurrentUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(value, out var userId))
        {
            throw new InvalidOperationException("Authenticated user id is invalid.");
        }

        return userId;
    }

    protected ObjectResult ToProblem(Error? error)
    {
        var status = error?.Code switch
        {
            string code when code.Contains("not_found", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status404NotFound,
            string code when code.Contains("duplicate", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status409Conflict,
            string code when code.Contains("auth.", StringComparison.OrdinalIgnoreCase) => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status400BadRequest
        };

        return Problem(statusCode: status, title: error?.Code ?? "error", detail: error?.Message ?? "Request failed.");
    }
}
