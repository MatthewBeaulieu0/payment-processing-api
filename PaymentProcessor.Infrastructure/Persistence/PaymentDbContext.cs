using Microsoft.EntityFrameworkCore;
using PaymentProcessor.Domain.Entities;

namespace PaymentProcessor.Infrastructure.Persistence;

public sealed class PaymentDbContext(DbContextOptions<PaymentDbContext> options) : DbContext(options)
{
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentAttempt> PaymentAttempts => Set<PaymentAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var payment = modelBuilder.Entity<Payment>();
        payment.ToTable("Payments");
        payment.HasKey(x => x.Id);
        payment.Property(x => x.Amount).HasPrecision(18, 2);
        payment.Property(x => x.Currency).HasMaxLength(3).IsRequired();
        payment.Property(x => x.MerchantId).HasMaxLength(100).IsRequired();
        payment.Property(x => x.PaymentReference).HasMaxLength(100).IsRequired();
        payment.HasIndex(x => x.PaymentReference).IsUnique();
        payment.Navigation(x => x.Attempts).HasField("_attempts");

        var attempt = modelBuilder.Entity<PaymentAttempt>();
        attempt.ToTable("PaymentAttempts");
        attempt.HasKey(x => x.Id);
        attempt.Property(x => x.ErrorMessage).HasMaxLength(500);
        attempt.HasOne<Payment>()
            .WithMany(x => x.Attempts)
            .HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);
        attempt.HasIndex(x => new { x.PaymentId, x.AttemptNumber }).IsUnique();
    }
}
