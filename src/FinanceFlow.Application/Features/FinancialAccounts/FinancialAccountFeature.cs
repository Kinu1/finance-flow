using FluentValidation;
using FinanceFlow.Application.Abstractions;
using FinanceFlow.Application.Common;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Domain.Entities;
using Mapster;
using MediatR;

namespace FinanceFlow.Application.Features.FinancialAccounts;

public sealed record GetFinancialAccountsQuery(int Page = 1, int PageSize = 20)
    : IRequest<Result<PagedResponse<FinancialAccountDto>>>;

public sealed record GetFinancialAccountByIdQuery(Guid Id) : IRequest<Result<FinancialAccountDto>>;

public sealed record CreateFinancialAccountCommand(string Name, string? BankName, decimal OpeningBalance)
    : IRequest<Result<FinancialAccountDto>>;

public sealed record UpdateFinancialAccountCommand(Guid Id, string Name, string? BankName)
    : IRequest<Result<FinancialAccountDto>>;

public sealed record DeleteFinancialAccountCommand(Guid Id) : IRequest<Result>;

public sealed class CreateFinancialAccountCommandValidator : AbstractValidator<CreateFinancialAccountCommand>
{
    public CreateFinancialAccountCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(120);
        RuleFor(command => command.BankName).MaximumLength(120);
        RuleFor(command => command.OpeningBalance).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateFinancialAccountCommandValidator : AbstractValidator<UpdateFinancialAccountCommand>
{
    public UpdateFinancialAccountCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Name).NotEmpty().MaximumLength(120);
        RuleFor(command => command.BankName).MaximumLength(120);
    }
}

public sealed class GetFinancialAccountsQueryHandler : IRequestHandler<GetFinancialAccountsQuery, Result<PagedResponse<FinancialAccountDto>>>
{
    private readonly IFinancialAccountRepository _accounts;

    public GetFinancialAccountsQueryHandler(IFinancialAccountRepository accounts)
    {
        _accounts = accounts;
    }

    public async Task<Result<PagedResponse<FinancialAccountDto>>> Handle(GetFinancialAccountsQuery request, CancellationToken cancellationToken)
    {
        var accounts = await _accounts.ListAsync(cancellationToken);
        var mapped = accounts.OrderBy(account => account.Name).Select(account => account.Adapt<FinancialAccountDto>());
        return Result<PagedResponse<FinancialAccountDto>>.Success(
            PagedResponse<FinancialAccountDto>.Create(mapped, request.Page, request.PageSize));
    }
}

public sealed class GetFinancialAccountByIdQueryHandler : IRequestHandler<GetFinancialAccountByIdQuery, Result<FinancialAccountDto>>
{
    private readonly IFinancialAccountRepository _accounts;

    public GetFinancialAccountByIdQueryHandler(IFinancialAccountRepository accounts)
    {
        _accounts = accounts;
    }

    public async Task<Result<FinancialAccountDto>> Handle(GetFinancialAccountByIdQuery request, CancellationToken cancellationToken)
    {
        var account = await _accounts.GetByIdAsync(request.Id, cancellationToken);
        return account is null
            ? Result<FinancialAccountDto>.Failure("financial_accounts.not_found", "Financial account was not found.")
            : Result<FinancialAccountDto>.Success(account.Adapt<FinancialAccountDto>());
    }
}

public sealed class CreateFinancialAccountCommandHandler : IRequestHandler<CreateFinancialAccountCommand, Result<FinancialAccountDto>>
{
    private readonly IFinancialAccountRepository _accounts;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public CreateFinancialAccountCommandHandler(IFinancialAccountRepository accounts, IAuditLogRepository auditLogs, ICurrentUser currentUser, IUnitOfWork unitOfWork)
    {
        _accounts = accounts;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<FinancialAccountDto>> Handle(CreateFinancialAccountCommand request, CancellationToken cancellationToken)
    {
        if (await _accounts.ExistsByNameAsync(request.Name, null, cancellationToken))
        {
            return Result<FinancialAccountDto>.Failure("financial_accounts.duplicate_name", "A financial account with this name already exists.");
        }

        var account = new FinancialAccount(request.Name, request.BankName, request.OpeningBalance);
        _accounts.Add(account);
        _auditLogs.Add(new AuditLog(_currentUser.UserId, "CREATE", nameof(FinancialAccount), account.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<FinancialAccountDto>.Success(account.Adapt<FinancialAccountDto>());
    }
}

public sealed class UpdateFinancialAccountCommandHandler : IRequestHandler<UpdateFinancialAccountCommand, Result<FinancialAccountDto>>
{
    private readonly IFinancialAccountRepository _accounts;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateFinancialAccountCommandHandler(IFinancialAccountRepository accounts, IAuditLogRepository auditLogs, ICurrentUser currentUser, IUnitOfWork unitOfWork)
    {
        _accounts = accounts;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<FinancialAccountDto>> Handle(UpdateFinancialAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await _accounts.GetByIdAsync(request.Id, cancellationToken);
        if (account is null)
        {
            return Result<FinancialAccountDto>.Failure("financial_accounts.not_found", "Financial account was not found.");
        }

        if (await _accounts.ExistsByNameAsync(request.Name, request.Id, cancellationToken))
        {
            return Result<FinancialAccountDto>.Failure("financial_accounts.duplicate_name", "A financial account with this name already exists.");
        }

        account.Update(request.Name, request.BankName);
        _auditLogs.Add(new AuditLog(_currentUser.UserId, "UPDATE", nameof(FinancialAccount), account.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result<FinancialAccountDto>.Success(account.Adapt<FinancialAccountDto>());
    }
}

public sealed class DeleteFinancialAccountCommandHandler : IRequestHandler<DeleteFinancialAccountCommand, Result>
{
    private readonly IFinancialAccountRepository _accounts;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteFinancialAccountCommandHandler(IFinancialAccountRepository accounts, IAuditLogRepository auditLogs, ICurrentUser currentUser, IUnitOfWork unitOfWork)
    {
        _accounts = accounts;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteFinancialAccountCommand request, CancellationToken cancellationToken)
    {
        var account = await _accounts.GetByIdAsync(request.Id, cancellationToken);
        if (account is null)
        {
            return Result.Failure("financial_accounts.not_found", "Financial account was not found.");
        }

        account.MarkDeleted(_currentUser.UserId);
        _auditLogs.Add(new AuditLog(_currentUser.UserId, "DELETE", nameof(FinancialAccount), account.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
