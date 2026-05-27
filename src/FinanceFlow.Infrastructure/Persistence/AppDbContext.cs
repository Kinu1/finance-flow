using FinanceFlow.Application.Abstractions;
using FinanceFlow.Domain.Common;
using FinanceFlow.Domain.Entities;
using FinanceFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace FinanceFlow.Infrastructure.Persistence;

public sealed class AppDbContext : DbContext
{
    private readonly ICurrentUser? _currentUser;

    public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUser? currentUser = null)
        : base(options)
    {
        _currentUser = currentUser;
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<FinancialAccount> FinancialAccounts => Set<FinancialAccount>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Name).HasMaxLength(120).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(180).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(512).IsRequired();
            entity.Property(user => user.Role).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.HasIndex(user => user.Email).IsUnique();
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens");
            entity.HasKey(token => token.Id);
            entity.Property(token => token.TokenHash).HasMaxLength(128).IsRequired();
            entity.Property(token => token.ReplacedByTokenHash).HasMaxLength(128);
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasOne(token => token.User).WithMany().HasForeignKey(token => token.UserId);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("categories");
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Name).HasMaxLength(120).IsRequired();
            entity.Property(category => category.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(category => category.Description).HasMaxLength(500);
            entity.HasIndex(category => new { category.Name, category.DeletedAt }).IsUnique();
            entity.HasQueryFilter(category => category.DeletedAt == null);
        });

        modelBuilder.Entity<FinancialAccount>(entity =>
        {
            entity.ToTable("financial_accounts");
            entity.HasKey(account => account.Id);
            entity.Property(account => account.Name).HasMaxLength(120).IsRequired();
            entity.Property(account => account.BankName).HasMaxLength(120);
            entity.Property(account => account.OpeningBalance).HasColumnType("numeric(10,2)");
            entity.Property(account => account.CurrentBalance).HasColumnType("numeric(10,2)");
            entity.HasIndex(account => new { account.Name, account.DeletedAt }).IsUnique();
            entity.HasQueryFilter(account => account.DeletedAt == null);
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.ToTable("transactions");
            entity.HasKey(transaction => transaction.Id);
            entity.Property(transaction => transaction.Description).HasMaxLength(160).IsRequired();
            entity.Property(transaction => transaction.Amount).HasColumnType("numeric(10,2)");
            entity.Property(transaction => transaction.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.Property(transaction => transaction.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
            entity.HasOne(transaction => transaction.Category).WithMany().HasForeignKey(transaction => transaction.CategoryId);
            entity.HasOne(transaction => transaction.FinancialAccount).WithMany().HasForeignKey(transaction => transaction.FinancialAccountId);
            entity.HasIndex(transaction => transaction.DueDate);
            entity.HasIndex(transaction => transaction.Status);
            entity.HasIndex(transaction => transaction.Type);
            entity.HasQueryFilter(transaction => transaction.DeletedAt == null);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");
            entity.HasKey(auditLog => auditLog.Id);
            entity.Property(auditLog => auditLog.Action).HasMaxLength(60).IsRequired();
            entity.Property(auditLog => auditLog.EntityName).HasMaxLength(120).IsRequired();
            entity.Property(auditLog => auditLog.Details).HasMaxLength(1000);
            entity.HasIndex(auditLog => auditLog.CreatedAt);
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditFields();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void ApplyAuditFields()
    {
        var now = DateTimeOffset.UtcNow;
        var userId = _currentUser?.UserId;

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.CreatedByUserId = userId;
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
                entry.Entity.UpdatedByUserId = userId;
            }
        }
    }
}
