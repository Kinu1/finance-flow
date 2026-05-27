using FinanceFlow.Domain.Common;
using FinanceFlow.Domain.Exceptions;

namespace FinanceFlow.Domain.Entities;

public sealed class FinancialAccount : AuditableEntity
{
    private FinancialAccount()
    {
    }

    public FinancialAccount(string name, string? bankName, decimal openingBalance)
    {
        Rename(name);
        BankName = string.IsNullOrWhiteSpace(bankName) ? null : bankName.Trim();
        OpeningBalance = openingBalance;
        CurrentBalance = openingBalance;
    }

    public string Name { get; private set; } = string.Empty;
    public string? BankName { get; private set; }
    public decimal OpeningBalance { get; private set; }
    public decimal CurrentBalance { get; private set; }

    public void Update(string name, string? bankName)
    {
        Rename(name);
        BankName = string.IsNullOrWhiteSpace(bankName) ? null : bankName.Trim();
    }

    public void ApplyMovement(decimal amount)
    {
        CurrentBalance += amount;
    }

    private void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Financial account name is required.");
        }

        Name = name.Trim();
    }
}
