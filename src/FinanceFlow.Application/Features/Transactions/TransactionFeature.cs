using System.Text;
using FluentValidation;
using FinanceFlow.Application.Abstractions;
using FinanceFlow.Application.Common;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Domain.Entities;
using FinanceFlow.Domain.Enums;
using MediatR;

namespace FinanceFlow.Application.Features.Transactions;

public sealed record GetTransactionsQuery(
    TransactionType? Type,
    TransactionStatus? Status,
    DateOnly? DueFrom,
    DateOnly? DueTo,
    Guid? CategoryId,
    Guid? FinancialAccountId,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedResponse<TransactionDto>>>;

public sealed record GetTransactionByIdQuery(Guid Id) : IRequest<Result<TransactionDto>>;

public sealed record CreateTransactionCommand(
    string Description,
    decimal Amount,
    TransactionType Type,
    DateOnly DueDate,
    Guid CategoryId,
    Guid FinancialAccountId,
    DateOnly? PaidAt) : IRequest<Result<TransactionDto>>;

public sealed record UpdateTransactionCommand(
    Guid Id,
    string Description,
    decimal Amount,
    TransactionType Type,
    TransactionStatus Status,
    DateOnly DueDate,
    Guid CategoryId,
    Guid FinancialAccountId,
    DateOnly? PaidAt) : IRequest<Result<TransactionDto>>;

public sealed record DeleteTransactionCommand(Guid Id) : IRequest<Result>;
public sealed record TransactionsCsvQuery(TransactionType? Type, TransactionStatus? Status) : IRequest<Result<string>>;

public sealed class CreateTransactionCommandValidator : AbstractValidator<CreateTransactionCommand>
{
    public CreateTransactionCommandValidator()
    {
        RuleFor(command => command.Description).NotEmpty().MaximumLength(160);
        RuleFor(command => command.Amount).GreaterThan(0).PrecisionScale(10, 2, false);
        RuleFor(command => command.Type).IsInEnum();
        RuleFor(command => command.CategoryId).NotEmpty();
        RuleFor(command => command.FinancialAccountId).NotEmpty();
    }
}

public sealed class UpdateTransactionCommandValidator : AbstractValidator<UpdateTransactionCommand>
{
    public UpdateTransactionCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Description).NotEmpty().MaximumLength(160);
        RuleFor(command => command.Amount).GreaterThan(0).PrecisionScale(10, 2, false);
        RuleFor(command => command.Type).IsInEnum();
        RuleFor(command => command.Status).IsInEnum();
        RuleFor(command => command.CategoryId).NotEmpty();
        RuleFor(command => command.FinancialAccountId).NotEmpty();
        RuleFor(command => command.PaidAt)
            .NotNull()
            .When(command => command.Status == TransactionStatus.Paid)
            .WithMessage("paidAt is required when status is Paid.");
    }
}

public sealed class GetTransactionsQueryHandler : IRequestHandler<GetTransactionsQuery, Result<PagedResponse<TransactionDto>>>
{
    private readonly ITransactionRepository _transactions;

    public GetTransactionsQueryHandler(ITransactionRepository transactions)
    {
        _transactions = transactions;
    }

    public async Task<Result<PagedResponse<TransactionDto>>> Handle(GetTransactionsQuery request, CancellationToken cancellationToken)
    {
        var mapped = await FilterAsync(_transactions, request.Type, request.Status, request.DueFrom, request.DueTo, request.CategoryId, request.FinancialAccountId, cancellationToken);
        return Result<PagedResponse<TransactionDto>>.Success(
            PagedResponse<TransactionDto>.Create(mapped, request.Page, request.PageSize));
    }

    internal static async Task<IReadOnlyList<TransactionDto>> FilterAsync(
        ITransactionRepository transactions,
        TransactionType? type,
        TransactionStatus? status,
        DateOnly? dueFrom,
        DateOnly? dueTo,
        Guid? categoryId,
        Guid? accountId,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var all = await transactions.ListAsync(cancellationToken);
        return all
            .Where(transaction => !type.HasValue || transaction.Type == type)
            .Where(transaction => !status.HasValue || transaction.EffectiveStatus(today) == status)
            .Where(transaction => !dueFrom.HasValue || transaction.DueDate >= dueFrom)
            .Where(transaction => !dueTo.HasValue || transaction.DueDate <= dueTo)
            .Where(transaction => !categoryId.HasValue || transaction.CategoryId == categoryId)
            .Where(transaction => !accountId.HasValue || transaction.FinancialAccountId == accountId)
            .OrderBy(transaction => transaction.DueDate)
            .ThenBy(transaction => transaction.Description)
            .Select(transaction => ToDto(transaction, today))
            .ToList();
    }

    internal static TransactionDto ToDto(Transaction transaction, DateOnly today) =>
        new(
            transaction.Id,
            transaction.Description,
            transaction.Amount,
            transaction.Type,
            transaction.EffectiveStatus(today),
            transaction.DueDate,
            transaction.PaidAt,
            transaction.CategoryId,
            transaction.Category.Name,
            transaction.FinancialAccountId,
            transaction.FinancialAccount.Name,
            transaction.CreatedAt,
            transaction.UpdatedAt);
}

public sealed class GetTransactionByIdQueryHandler : IRequestHandler<GetTransactionByIdQuery, Result<TransactionDto>>
{
    private readonly ITransactionRepository _transactions;

    public GetTransactionByIdQueryHandler(ITransactionRepository transactions)
    {
        _transactions = transactions;
    }

    public async Task<Result<TransactionDto>> Handle(GetTransactionByIdQuery request, CancellationToken cancellationToken)
    {
        var transaction = await _transactions.GetByIdAsync(request.Id, cancellationToken);
        return transaction is null
            ? Result<TransactionDto>.Failure("transactions.not_found", "Transaction was not found.")
            : Result<TransactionDto>.Success(GetTransactionsQueryHandler.ToDto(transaction, DateOnly.FromDateTime(DateTime.UtcNow)));
    }
}

public sealed class CreateTransactionCommandHandler : IRequestHandler<CreateTransactionCommand, Result<TransactionDto>>
{
    private readonly ITransactionRepository _transactions;
    private readonly ICategoryRepository _categories;
    private readonly IFinancialAccountRepository _accounts;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public CreateTransactionCommandHandler(
        ITransactionRepository transactions,
        ICategoryRepository categories,
        IFinancialAccountRepository accounts,
        IAuditLogRepository auditLogs,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _transactions = transactions;
        _categories = categories;
        _accounts = accounts;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<TransactionDto>> Handle(CreateTransactionCommand request, CancellationToken cancellationToken)
    {
        var category = await _categories.GetByIdAsync(request.CategoryId, cancellationToken);
        var account = await _accounts.GetByIdAsync(request.FinancialAccountId, cancellationToken);
        if (category is null)
        {
            return Result<TransactionDto>.Failure("categories.not_found", "Category was not found.");
        }

        if (account is null)
        {
            return Result<TransactionDto>.Failure("financial_accounts.not_found", "Financial account was not found.");
        }

        if (category.Type != request.Type)
        {
            return Result<TransactionDto>.Failure("transactions.category_type_mismatch", "Category type must match transaction type.");
        }

        var transaction = new Transaction(request.Description, request.Amount, request.Type, request.DueDate, request.CategoryId, request.FinancialAccountId, request.PaidAt);
        if (transaction.Status == TransactionStatus.Paid)
        {
            account.ApplyMovement(transaction.Type == TransactionType.Income ? transaction.Amount : -transaction.Amount);
        }

        _transactions.Add(transaction);
        _auditLogs.Add(new AuditLog(_currentUser.UserId, "CREATE", nameof(Transaction), transaction.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        transaction = await _transactions.GetByIdAsync(transaction.Id, cancellationToken) ?? transaction;
        return Result<TransactionDto>.Success(GetTransactionsQueryHandler.ToDto(transaction, DateOnly.FromDateTime(DateTime.UtcNow)));
    }
}

public sealed class UpdateTransactionCommandHandler : IRequestHandler<UpdateTransactionCommand, Result<TransactionDto>>
{
    private readonly ITransactionRepository _transactions;
    private readonly ICategoryRepository _categories;
    private readonly IFinancialAccountRepository _accounts;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateTransactionCommandHandler(
        ITransactionRepository transactions,
        ICategoryRepository categories,
        IFinancialAccountRepository accounts,
        IAuditLogRepository auditLogs,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork)
    {
        _transactions = transactions;
        _categories = categories;
        _accounts = accounts;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<TransactionDto>> Handle(UpdateTransactionCommand request, CancellationToken cancellationToken)
    {
        var transaction = await _transactions.GetByIdAsync(request.Id, cancellationToken);
        if (transaction is null)
        {
            return Result<TransactionDto>.Failure("transactions.not_found", "Transaction was not found.");
        }

        var category = await _categories.GetByIdAsync(request.CategoryId, cancellationToken);
        var account = await _accounts.GetByIdAsync(request.FinancialAccountId, cancellationToken);
        if (category is null || account is null)
        {
            return Result<TransactionDto>.Failure("transactions.invalid_reference", "Category or financial account was not found.");
        }

        if (category.Type != request.Type)
        {
            return Result<TransactionDto>.Failure("transactions.category_type_mismatch", "Category type must match transaction type.");
        }

        var previousAccount = transaction.FinancialAccount;
        var previousMovement = MovementFor(transaction);

        transaction.Update(request.Description, request.Amount, request.Type, request.DueDate, request.CategoryId, request.FinancialAccountId, request.PaidAt, request.Status);

        var newMovement = MovementFor(transaction);
        if (previousAccount.Id == account.Id)
        {
            account.ApplyMovement(newMovement - previousMovement);
        }
        else
        {
            previousAccount.ApplyMovement(-previousMovement);
            account.ApplyMovement(newMovement);
        }

        _auditLogs.Add(new AuditLog(_currentUser.UserId, "UPDATE", nameof(Transaction), transaction.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        transaction = await _transactions.GetByIdAsync(transaction.Id, cancellationToken) ?? transaction;
        return Result<TransactionDto>.Success(GetTransactionsQueryHandler.ToDto(transaction, DateOnly.FromDateTime(DateTime.UtcNow)));
    }

    private static decimal MovementFor(Transaction transaction)
    {
        if (transaction.Status != TransactionStatus.Paid)
        {
            return 0m;
        }

        return transaction.Type == TransactionType.Income ? transaction.Amount : -transaction.Amount;
    }
}

public sealed class DeleteTransactionCommandHandler : IRequestHandler<DeleteTransactionCommand, Result>
{
    private readonly ITransactionRepository _transactions;
    private readonly IAuditLogRepository _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteTransactionCommandHandler(ITransactionRepository transactions, IAuditLogRepository auditLogs, ICurrentUser currentUser, IUnitOfWork unitOfWork)
    {
        _transactions = transactions;
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(DeleteTransactionCommand request, CancellationToken cancellationToken)
    {
        var transaction = await _transactions.GetByIdAsync(request.Id, cancellationToken);
        if (transaction is null)
        {
            return Result.Failure("transactions.not_found", "Transaction was not found.");
        }

        if (transaction.Status == TransactionStatus.Paid)
        {
            var movement = transaction.Type == TransactionType.Income ? transaction.Amount : -transaction.Amount;
            transaction.FinancialAccount.ApplyMovement(-movement);
        }

        transaction.MarkDeleted(_currentUser.UserId);
        _auditLogs.Add(new AuditLog(_currentUser.UserId, "DELETE", nameof(Transaction), transaction.Id));
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}

public sealed class TransactionsCsvQueryHandler : IRequestHandler<TransactionsCsvQuery, Result<string>>
{
    private readonly ITransactionRepository _transactions;

    public TransactionsCsvQueryHandler(ITransactionRepository transactions)
    {
        _transactions = transactions;
    }

    public async Task<Result<string>> Handle(TransactionsCsvQuery request, CancellationToken cancellationToken)
    {
        var transactions = await GetTransactionsQueryHandler.FilterAsync(_transactions, request.Type, request.Status, null, null, null, null, cancellationToken);
        var builder = new StringBuilder();
        builder.AppendLine("id,description,amount,type,status,dueDate,paidAt,category,financialAccount");

        foreach (var transaction in transactions)
        {
            builder.AppendLine(string.Join(
                ',',
                Escape(transaction.Id.ToString()),
                Escape(transaction.Description),
                transaction.Amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture),
                transaction.Type,
                transaction.Status,
                transaction.DueDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                transaction.PaidAt?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
                Escape(transaction.CategoryName),
                Escape(transaction.FinancialAccountName)));
        }

        return Result<string>.Success(builder.ToString());
    }

    private static string Escape(string value)
    {
        if (!value.Contains(',') && !value.Contains('"') && !value.Contains('\n'))
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
