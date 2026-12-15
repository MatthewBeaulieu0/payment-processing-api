using Microsoft.EntityFrameworkCore;
using PaymentProcessor.Domain.Entities;

namespace PaymentProcessor.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    private static readonly string[] SeededMerchantIds =
        ["M001", "M002", "M003", "M004", "M005"];

    public static async Task InitializeAsync(
        PaymentDbContext dbContext,
        bool resetDatabase,
        CancellationToken cancellationToken = default)
    {
        if (resetDatabase)
        {
            await dbContext.Database.EnsureDeletedAsync(cancellationToken);
        }

        await dbContext.Database.EnsureCreatedAsync(cancellationToken);

        await dbContext.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS "Merchants" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_Merchants" PRIMARY KEY,
                "Name" TEXT NOT NULL
            );
            """,
            cancellationToken);

        var existingMerchantIds = await dbContext.Merchants
            .Where(x => SeededMerchantIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var missingMerchants = SeededMerchantIds
            .Except(existingMerchantIds)
            .Select(id => new Merchant(id, $"Merchant {id[^3..]}"))
            .ToList();

        if (missingMerchants.Count > 0)
        {
            await dbContext.Merchants.AddRangeAsync(missingMerchants, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
