using FinanceFlow.Application.Abstractions;
using FinanceFlow.Application.Common;
using FinanceFlow.Application.DTOs;
using FinanceFlow.Domain.Enums;
using MediatR;

namespace FinanceFlow.Application.Features.Dashboard;

public sealed record DashboardSummaryQuery : IRequest<Result<DashboardSummaryDto>>;

public sealed class DashboardSummaryQueryHandler : IRequestHandler<DashboardSummaryQuery, Result<DashboardSummaryDto>>
{
    private readonly ITransactionRepository _transactions;

    public DashboardSummaryQueryHandler(ITransactionRepository transactions)
    {
        _transactions = transactions;
    }

    public async Task<Result<DashboardSummaryDto>> Handle(DashboardSummaryQuery request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var transactions = await _transactions.ListAsync(cancellationToken);
        var activeTransactions = transactions.Where(transaction => transaction.Status != TransactionStatus.Canceled).ToList();

        var totalReceivable = activeTransactions
            .Where(transaction => transaction.Type == TransactionType.Income && transaction.EffectiveStatus(today) != TransactionStatus.Paid)
            .Sum(transaction => transaction.Amount);

        var totalPayable = activeTransactions
            .Where(transaction => transaction.Type == TransactionType.Expense && transaction.EffectiveStatus(today) != TransactionStatus.Paid)
            .Sum(transaction => transaction.Amount);

        var paidIncome = activeTransactions
            .Where(transaction => transaction.Type == TransactionType.Income && transaction.Status == TransactionStatus.Paid)
            .Sum(transaction => transaction.Amount);

        var paidExpense = activeTransactions
            .Where(transaction => transaction.Type == TransactionType.Expense && transaction.Status == TransactionStatus.Paid)
            .Sum(transaction => transaction.Amount);

        var summary = new DashboardSummaryDto(
            totalReceivable,
            totalPayable,
            paidIncome,
            paidExpense,
            paidIncome - paidExpense,
            activeTransactions.Count(transaction => transaction.EffectiveStatus(today) == TransactionStatus.Overdue),
            activeTransactions.Count(transaction => transaction.EffectiveStatus(today) == TransactionStatus.Pending));

        return Result<DashboardSummaryDto>.Success(summary);
    }
}
