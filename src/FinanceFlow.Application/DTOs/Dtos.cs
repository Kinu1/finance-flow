using FinanceFlow.Domain.Enums;

namespace FinanceFlow.Application.DTOs;

public sealed record UserDto(Guid Id, string Name, string Email, UserRole Role);

public sealed record AuthResponseDto(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    UserDto User);

public sealed record CategoryDto(
    Guid Id,
    string Name,
    TransactionType Type,
    string? Description,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record FinancialAccountDto(
    Guid Id,
    string Name,
    string? BankName,
    decimal OpeningBalance,
    decimal CurrentBalance,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record TransactionDto(
    Guid Id,
    string Description,
    decimal Amount,
    TransactionType Type,
    TransactionStatus Status,
    DateOnly DueDate,
    DateOnly? PaidAt,
    Guid CategoryId,
    string CategoryName,
    Guid FinancialAccountId,
    string FinancialAccountName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);

public sealed record DashboardSummaryDto(
    decimal TotalReceivable,
    decimal TotalPayable,
    decimal PaidIncome,
    decimal PaidExpense,
    decimal NetPaid,
    int OverdueCount,
    int PendingCount);
