using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PaymentProcessor.Domain.Entities;
using PaymentProcessor.Domain.ValueObjects;
using PaymentProcessor.Infrastructure.Persistence;

namespace PaymentProcessor.Infrastructure.Tests;

public sealed class DatabaseInitializerTests
{
    [Fact]
    public async Task InitializeAsync_WhenResetIsEnabled_ClearsPaymentsAndSeedsMerchants()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PaymentDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new PaymentDbContext(options);
        await DatabaseInitializer.InitializeAsync(dbContext, resetDatabase: false);

        await dbContext.Payments.AddAsync(
            new Payment(Money.Create(10m, "CAD"), "M001", "OLD-PAYMENT"));
        await dbContext.SaveChangesAsync();

        await DatabaseInitializer.InitializeAsync(dbContext, resetDatabase: true);

        Assert.Empty(await dbContext.Payments.ToListAsync());
        Assert.Equal(5, await dbContext.Merchants.CountAsync());
        Assert.Equal(
            ["M001", "M002", "M003", "M004", "M005"],
            await dbContext.Merchants
                .OrderBy(x => x.Id)
                .Select(x => x.Id)
                .ToListAsync());
    }
}
