using FinanceFlow.Application.DTOs;
using FinanceFlow.Application.Features.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinanceFlow.Api.Controllers;

[Route("api/v1/auth")]
public sealed class AuthController : ApiControllerBase
{
    private readonly ISender _sender;

    public AuthController(ISender sender)
    {
        _sender = sender;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken));

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponseDto>> Refresh(RefreshRequest request, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new RefreshTokenCommand(request.RefreshToken), cancellationToken));

    [Authorize]
    [HttpPost("logout")]
    public async Task<ActionResult> Logout(RefreshRequest request, CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new LogoutCommand(request.RefreshToken), cancellationToken));

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me(CancellationToken cancellationToken) =>
        FromResult(await _sender.Send(new MeQuery(CurrentUserId()), cancellationToken));
}

public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshRequest(string RefreshToken);
