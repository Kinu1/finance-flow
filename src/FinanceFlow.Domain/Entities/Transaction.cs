using FinanceFlow.Domain.Common;
using FinanceFlow.Domain.Enums;
using FinanceFlow.Domain.Exceptions;

namespace FinanceFlow.Domain.Entities;

public sealed class Transaction : AuditableEntity
{
    private Transaction()
    {
    }

    public Transaction(
        string description,
        decimal amount,
        TransactionType type,
        DateOnly dueDate,
        Guid categoryId,
        Guid financialAccountId,
        DateOnly? paidAt)
    {
        ApplyCore(description, amount, type, dueDate, categoryId, financialAccountId);

        if (paidAt.HasValue)
        {
            MarkAsPaid(paidAt.Value);
        }
        else
        {
            Status = TransactionStatus.Pending;
        }
    }

    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public TransactionType Type { get; private set; }
    public TransactionStatus Status { get; private set; } = TransactionStatus.Pending;
    public DateOnly DueDate { get; private set; }
    public DateOnly? PaidAt { get; private set; }
    public Guid CategoryId { get; private set; }
    public Category Category { get; private set; } = null!;
    public Guid FinancialAccountId { get; private set; }
    public FinancialAccount FinancialAccount { get; private set; } = null!;

    public TransactionStatus EffectiveStatus(DateOnly today)
    {
        if (Status == TransactionStatus.Pending && DueDate < today)
        {
            return TransactionStatus.Overdue;
        }

        return Status;
    }

    public void Update(
        string description,
        decimal amount,
        TransactionType type,
        DateOnly dueDate,
        Guid categoryId,
        Guid financialAccountId,
        DateOnly? paidAt,
        TransactionStatus status)
    {
        ApplyCore(description, amount, type, dueDate, categoryId, financialAccountId);

        if (status == TransactionStatus.Paid)
        {
            if (!paidAt.HasValue)
            {
                throw new DomainException("Paid transactions require paidAt.");
            }

            MarkAsPaid(paidAt.Value);
            return;
        }

        PaidAt = paidAt;
        Status = status == TransactionStatus.Overdue ? TransactionStatus.Pending : status;
    }

    public void MarkAsPaid(DateOnly paidAt)
    {
        PaidAt = paidAt;
        Status = TransactionStatus.Paid;
    }

    public void Cancel()
    {
        Status = TransactionStatus.Canceled;
    }

    private void ApplyCore(
        string description,
        decimal amount,
        TransactionType type,
        DateOnly dueDate,
        Guid categoryId,
        Guid financialAccountId)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("Transaction description is required.");
        }

        if (amount <= 0)
        {
            throw new DomainException("Transaction amount must be greater than zero.");
        }

        Description = description.Trim();
        Amount = decimal.Round(amount, 2);
        Type = type;
        DueDate = dueDate;
        CategoryId = categoryId;
        FinancialAccountId = financialAccountId;
    }
}
