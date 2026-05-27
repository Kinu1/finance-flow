using FinanceFlow.Domain.Common;
using FinanceFlow.Domain.Enums;
using FinanceFlow.Domain.Exceptions;

namespace FinanceFlow.Domain.Entities;

public sealed class Category : AuditableEntity
{
    private Category()
    {
    }

    public Category(string name, TransactionType type, string? description)
    {
        Rename(name);
        Type = type;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public string Name { get; private set; } = string.Empty;
    public TransactionType Type { get; private set; }
    public string? Description { get; private set; }

    public void Update(string name, TransactionType type, string? description)
    {
        Rename(name);
        Type = type;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    private void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Category name is required.");
        }

        Name = name.Trim();
    }
}
