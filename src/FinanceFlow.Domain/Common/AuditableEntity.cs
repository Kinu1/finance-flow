namespace FinanceFlow.Domain.Common;

public abstract class AuditableEntity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public Guid? DeletedByUserId { get; set; }

    public bool IsDeleted => DeletedAt.HasValue;

    public void MarkDeleted(Guid? userId)
    {
        DeletedAt = DateTimeOffset.UtcNow;
        DeletedByUserId = userId;
    }
}
