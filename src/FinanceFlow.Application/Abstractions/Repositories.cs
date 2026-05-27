using FinanceFlow.Domain.Entities;

namespace FinanceFlow.Application.Abstractions;

public interface ICurrentUser
{
    Guid? UserId { get; }
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public sealed record IssuedToken(string AccessToken, DateTimeOffset AccessTokenExpiresAt, string RefreshToken, string RefreshTokenHash);

public interface ITokenService
{
    IssuedToken Issue(User user);
    string HashRefreshToken(string refreshToken);
}

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken);
    void Add(User user);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken);
    void Add(RefreshToken refreshToken);
}

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken);
    Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByNameAsync(string name, Guid? ignoredId, CancellationToken cancellationToken);
    void Add(Category category);
}

public interface IFinancialAccountRepository
{
    Task<IReadOnlyList<FinancialAccount>> ListAsync(CancellationToken cancellationToken);
    Task<FinancialAccount?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> ExistsByNameAsync(string name, Guid? ignoredId, CancellationToken cancellationToken);
    void Add(FinancialAccount account);
}

public interface ITransactionRepository
{
    Task<IReadOnlyList<Transaction>> ListAsync(CancellationToken cancellationToken);
    Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    void Add(Transaction transaction);
}

public interface IAuditLogRepository
{
    void Add(AuditLog auditLog);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
