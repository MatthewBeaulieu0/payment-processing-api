using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PaymentProcessor.Domain.Entities;
using PaymentProcessor.Domain.Enums;
using PaymentProcessor.Domain.ValueObjects;
using PaymentProcessor.Infrastructure.Persistence;

namespace PaymentProcessor.Infrastructure.Tests;

public sealed class EfPaymentRepositoryTests
{
    [Fact]
    public async Task MerchantExistsAsync_WhenMerchantIsSeeded_ReturnsTrue()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PaymentDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new PaymentDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var repository = new EfPaymentRepository(dbContext);

        var exists = await repository.MerchantExistsAsync("M001", CancellationToken.None);

        Assert.True(exists);
    }

    [Fact]
    public async Task GetByReferenceAsync_WhenPaymentExists_ReturnsPaymentAndAttempts()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PaymentDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new PaymentDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var payment = new Payment(Money.Create(100.50m, "CAD"), "M001", "INV-001");
        var attempt = payment.RecordAttempt(1, GatewayOutcome.Success);

        await dbContext.Payments.AddAsync(payment);
        await dbContext.PaymentAttempts.AddAsync(attempt);
        await dbContext.SaveChangesAsync();

        var repository = new EfPaymentRepository(dbContext);

        var result = await repository.GetByReferenceAsync("INV-001", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(payment.Id, result.Id);
        Assert.Single(result.Attempts);
        Assert.Equal(GatewayOutcome.Success, result.Attempts.Single().Outcome);
    }

    [Fact]
    public async Task GetOrAddAsync_WhenReferenceAlreadyExists_ReturnsExistingPayment()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<PaymentDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new PaymentDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var existing = new Payment(Money.Create(100.50m, "CAD"), "M001", "INV-001");
        await dbContext.Payments.AddAsync(existing);
        await dbContext.SaveChangesAsync();

        var duplicate = new Payment(Money.Create(999m, "USD"), "OTHER", "INV-001");
        var repository = new EfPaymentRepository(dbContext);

        var (payment, wasCreated) = await repository.GetOrAddAsync(
            duplicate,
            CancellationToken.None);

        Assert.False(wasCreated);
        Assert.Equal(existing.Id, payment.Id);
        Assert.Equal(100.50m, payment.Amount);
    }
}
