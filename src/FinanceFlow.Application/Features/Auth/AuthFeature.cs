using FluentValidation;
using FinanceFlow.Application.Abstractions;
using FinanceFlow.Application.Common;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Domain.Entities;
using Mapster;
using MediatR;

namespace FinanceFlow.Application.Features.Auth;

public sealed record LoginCommand(string Email, string Password) : IRequest<Result<AuthResponseDto>>;
public sealed record RefreshTokenCommand(string RefreshToken) : IRequest<Result<AuthResponseDto>>;
public sealed record LogoutCommand(string RefreshToken) : IRequest<Result>;
public sealed record MeQuery(Guid UserId) : IRequest<Result<UserDto>>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Email).NotEmpty().EmailAddress();
        RuleFor(command => command.Password).NotEmpty();
    }
}

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(command => command.RefreshToken).NotEmpty();
    }
}

public sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(command => command.RefreshToken).NotEmpty();
    }
}

public sealed class LoginCommandHandler : IRequestHandler<LoginCommand, Result<AuthResponseDto>>
{
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IAuditLogRepository _auditLogs;
    private readonly IUnitOfWork _unitOfWork;

    public LoginCommandHandler(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IAuditLogRepository auditLogs,
        IUnitOfWork unitOfWork)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _auditLogs = auditLogs;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<AuthResponseDto>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _users.GetByEmailAsync(request.Email, cancellationToken);
        if (user is null || !user.IsActive || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Result<AuthResponseDto>.Failure("auth.invalid_credentials", "Invalid email or password.");
        }

        var issuedToken = _tokenService.Issue(user);
        _refreshTokens.Add(new RefreshToken(user.Id, issuedToken.RefreshTokenHash, DateTimeOffset.UtcNow.AddDays(7)));
        _auditLogs.Add(new AuditLog(user.Id, "LOGIN", nameof(User), user.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AuthResponseDto>.Success(ToAuthResponse(user, issuedToken));
    }

    private static AuthResponseDto ToAuthResponse(User user, IssuedToken issuedToken) =>
        new(issuedToken.AccessToken, issuedToken.AccessTokenExpiresAt, issuedToken.RefreshToken, user.Adapt<UserDto>());
}

public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<AuthResponseDto>>
{
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly ITokenService _tokenService;
    private readonly IAuditLogRepository _auditLogs;
    private readonly IUnitOfWork _unitOfWork;

    public RefreshTokenCommandHandler(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        ITokenService tokenService,
        IAuditLogRepository auditLogs,
        IUnitOfWork unitOfWork)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _tokenService = tokenService;
        _auditLogs = auditLogs;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<AuthResponseDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);
        var storedToken = await _refreshTokens.GetByHashAsync(tokenHash, cancellationToken);
        if (storedToken is null || !storedToken.IsActive)
        {
            return Result<AuthResponseDto>.Failure("auth.invalid_refresh_token", "Refresh token is invalid or expired.");
        }

        var user = await _users.GetByIdAsync(storedToken.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return Result<AuthResponseDto>.Failure("auth.user_not_found", "User was not found.");
        }

        var issuedToken = _tokenService.Issue(user);
        storedToken.Revoke(issuedToken.RefreshTokenHash);
        _refreshTokens.Add(new RefreshToken(user.Id, issuedToken.RefreshTokenHash, DateTimeOffset.UtcNow.AddDays(7)));
        _auditLogs.Add(new AuditLog(user.Id, "REFRESH_TOKEN", nameof(RefreshToken), storedToken.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<AuthResponseDto>.Success(
            new AuthResponseDto(issuedToken.AccessToken, issuedToken.AccessTokenExpiresAt, issuedToken.RefreshToken, user.Adapt<UserDto>()));
    }
}

public sealed class LogoutCommandHandler : IRequestHandler<LogoutCommand, Result>
{
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly ITokenService _tokenService;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public LogoutCommandHandler(
        IRefreshTokenRepository refreshTokens,
        ITokenService tokenService,
        IAuditLogRepository auditLogs,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _refreshTokens = refreshTokens;
        _tokenService = tokenService;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);
        var storedToken = await _refreshTokens.GetByHashAsync(tokenHash, cancellationToken);
        if (storedToken is null)
        {
            return Result.Success();
        }

        storedToken.Revoke();
        _auditLogs.Add(new AuditLog(_currentUser.UserId, "LOGOUT", nameof(RefreshToken), storedToken.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public sealed class MeQueryHandler : IRequestHandler<MeQuery, Result<UserDto>>
{
    private readonly IUserRepository _users;

    public MeQueryHandler(IUserRepository users)
    {
        _users = users;
    }

    public async Task<Result<UserDto>> Handle(MeQuery request, CancellationToken cancellationToken)
    {
        var user = await _users.GetByIdAsync(request.UserId, cancellationToken);
        return user is null
            ? Result<UserDto>.Failure("users.not_found", "User was not found.")
            : Result<UserDto>.Success(user.Adapt<UserDto>());
    }
}
