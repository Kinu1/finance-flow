using FinanceFlow.Application.Abstractions;
using FinanceFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinanceFlow.Infrastructure.Persistence;

public sealed class UserRepository : IUserRepository
{
    private readonly AppDbContext _dbContext;

    public UserRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _dbContext.Users.FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        return _dbContext.Users.FirstOrDefaultAsync(user => user.Email == normalizedEmail, cancellationToken);
    }

    public void Add(User user) => _dbContext.Users.Add(user);
}

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly AppDbContext _dbContext;

    public RefreshTokenRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        _dbContext.RefreshTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public void Add(RefreshToken refreshToken) => _dbContext.RefreshTokens.Add(refreshToken);
}

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _dbContext;

    public CategoryRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken) =>
        await _dbContext.Categories.AsNoTracking().ToListAsync(cancellationToken);

    public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _dbContext.Categories.FirstOrDefaultAsync(category => category.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, Guid? ignoredId, CancellationToken cancellationToken)
    {
        var normalized = name.Trim().ToLowerInvariant();
        return _dbContext.Categories.AnyAsync(
            category => category.Name.ToLower() == normalized && (!ignoredId.HasValue || category.Id != ignoredId),
            cancellationToken);
    }

    public void Add(Category category) => _dbContext.Categories.Add(category);
}

public sealed class FinancialAccountRepository : IFinancialAccountRepository
{
    private readonly AppDbContext _dbContext;

    public FinancialAccountRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<FinancialAccount>> ListAsync(CancellationToken cancellationToken) =>
        await _dbContext.FinancialAccounts.AsNoTracking().ToListAsync(cancellationToken);

    public Task<FinancialAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _dbContext.FinancialAccounts.FirstOrDefaultAsync(account => account.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, Guid? ignoredId, CancellationToken cancellationToken)
    {
        var normalized = name.Trim().ToLowerInvariant();
        return _dbContext.FinancialAccounts.AnyAsync(
            account => account.Name.ToLower() == normalized && (!ignoredId.HasValue || account.Id != ignoredId),
            cancellationToken);
    }

    public void Add(FinancialAccount account) => _dbContext.FinancialAccounts.Add(account);
}

public sealed class TransactionRepository : ITransactionRepository
{
    private readonly AppDbContext _dbContext;

    public TransactionRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Transaction>> ListAsync(CancellationToken cancellationToken) =>
        await _dbContext.Transactions
            .Include(transaction => transaction.Category)
            .Include(transaction => transaction.FinancialAccount)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    public Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _dbContext.Transactions
            .Include(transaction => transaction.Category)
            .Include(transaction => transaction.FinancialAccount)
            .FirstOrDefaultAsync(transaction => transaction.Id == id, cancellationToken);

    public void Add(Transaction transaction) => _dbContext.Transactions.Add(transaction);
}

public sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly AppDbContext _dbContext;

    public AuditLogRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public void Add(AuditLog auditLog) => _dbContext.AuditLogs.Add(auditLog);
}

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _dbContext;

    public UnitOfWork(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
