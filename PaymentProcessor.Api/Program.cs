using Microsoft.EntityFrameworkCore;
using PaymentProcessor.Application.Contracts;
using PaymentProcessor.Application.Services;
using PaymentProcessor.Infrastructure.Gateways;
using PaymentProcessor.Infrastructure.Persistence;
using PaymentProcessor.Domain.Entities;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<PaymentDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Payments")));

builder.Services.AddScoped<IPaymentRepository, EfPaymentRepository>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddSingleton<IPaymentGateway, SimulatedPaymentGateway>();
builder.Services.AddSingleton<IRetryDelay, ExponentialRetryDelay>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    dbContext.Database.EnsureCreated();
    await dbContext.Database.ExecuteSqlRawAsync(
        """
        CREATE TABLE IF NOT EXISTS "Merchants" (
            "Id" TEXT NOT NULL CONSTRAINT "PK_Merchants" PRIMARY KEY,
            "Name" TEXT NOT NULL
        );
        """);

    var seededMerchantIds = new[] { "M001", "M002", "M003", "M004", "M005" };
    var existingMerchantIds = await dbContext.Merchants
        .Where(x => seededMerchantIds.Contains(x.Id))
        .Select(x => x.Id)
        .ToListAsync();

    var missingMerchants = seededMerchantIds
        .Except(existingMerchantIds)
        .Select(id => new Merchant(id, $"Merchant {id[^3..]}"))
        .ToList();

    if (missingMerchants.Count > 0)
    {
        await dbContext.Merchants.AddRangeAsync(missingMerchants);
        await dbContext.SaveChangesAsync();
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();
app.MapControllers();

app.Run();
