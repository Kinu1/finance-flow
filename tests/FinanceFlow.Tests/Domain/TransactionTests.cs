using FinanceFlow.Domain.Entities;
using FinanceFlow.Domain.Enums;
using FinanceFlow.Domain.Exceptions;
using FluentAssertions;

namespace FinanceFlow.Tests.Domain;

public sealed class TransactionTests
{
    [Fact]
    public void EffectiveStatus_ReturnsOverdue_WhenPendingTransactionIsPastDue()
    {
        var transaction = new Transaction(
            "Invoice",
            100m,
            TransactionType.Income,
            new DateOnly(2026, 1, 1),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null);

        var status = transaction.EffectiveStatus(new DateOnly(2026, 1, 2));

        status.Should().Be(TransactionStatus.Overdue);
    }

    [Fact]
    public void Update_ThrowsDomainException_WhenPaidTransactionHasNoPaidAt()
    {
        var transaction = new Transaction(
            "Supplier",
            200m,
            TransactionType.Expense,
            new DateOnly(2026, 1, 1),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null);

        var act = () => transaction.Update(
            "Supplier",
            200m,
            TransactionType.Expense,
            new DateOnly(2026, 1, 1),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            TransactionStatus.Paid);

        act.Should().Throw<DomainException>().WithMessage("*paidAt*");
    }
}
