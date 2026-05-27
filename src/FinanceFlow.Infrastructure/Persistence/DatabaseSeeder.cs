using FinanceFlow.Application.Abstractions;
using FinanceFlow.Domain.Entities;
using FinanceFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace FinanceFlow.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        AppDbContext dbContext,
        IPasswordHasher passwordHasher,
        IConfiguration configuration,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var adminEmail = configuration["Seed:AdminEmail"]
            ?? throw new InvalidOperationException("Seed:AdminEmail is not configured.");
        var adminPassword = configuration["Seed:AdminPassword"]
            ?? throw new InvalidOperationException("Seed:AdminPassword is not configured.");

        var admin = new User("FinanceFlow Admin", adminEmail, passwordHasher.Hash(adminPassword), UserRole.ADMIN);
        var manager = new User(
            "FinanceFlow Manager",
            configuration["Seed:ManagerEmail"] ?? "manager.demo@financeflow.local",
            passwordHasher.Hash(configuration["Seed:ManagerPassword"] ?? adminPassword),
            UserRole.MANAGER);

        dbContext.Users.AddRange(admin, manager);

        var incomeCategory = new Category("Servicos", TransactionType.Income, "Receitas de servicos prestados");
        var expenseCategory = new Category("Fornecedores", TransactionType.Expense, "Despesas com fornecedores");
        var account = new FinancialAccount("Conta Principal", "Banco Demo", 5000m);

        dbContext.Categories.AddRange(incomeCategory, expenseCategory);
        dbContext.FinancialAccounts.Add(account);

        var paidTransaction = new Transaction(
            "Servico pago",
            1200m,
            TransactionType.Income,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-5)),
            incomeCategory.Id,
            account.Id,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-4)));
        account.ApplyMovement(1200m);

        dbContext.Transactions.AddRange(
            new Transaction("Contrato mensal", 3200m, TransactionType.Income, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(10)), incomeCategory.Id, account.Id, null),
            new Transaction("Pagamento fornecedor", 950m, TransactionType.Expense, DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)), expenseCategory.Id, account.Id, null),
            paidTransaction);

        dbContext.AuditLogs.Add(new AuditLog(admin.Id, "SEED", "Database", null, "Initial demo data created."));
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
