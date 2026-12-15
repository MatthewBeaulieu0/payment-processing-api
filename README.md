# Payment Processing API

A .NET 10 ASP.NET Core API that demonstrates durable payment processing with idempotency, retries, and a simulated payment gateway.

## Architecture

- `PaymentProcessor.Domain`: payment aggregate, attempts, statuses, and money value object.
- `PaymentProcessor.Application`: use-case orchestration and interfaces.
- `PaymentProcessor.Infrastructure`: EF Core SQLite persistence and simulated gateway.
- `PaymentProcessor.Api`: the single `POST /payments` controller.
- `PaymentProcessor.Application.Tests`: application behavior and retry tests.
- `PaymentProcessor.Infrastructure.Tests`: SQLite repository tests.
- `PaymentProcessor.Api.Tests`: controller tests.

## Run

Install the .NET 10 SDK normally, then run:

```powershell
dotnet run --project .\PaymentProcessor.Api\PaymentProcessor.Api.csproj
```

Open `http://localhost:5147/swagger`.

## Endpoint

`POST /payments`

```json
{
  "amount": 100.50,
  "currency": "CAD",
  "merchantId": "M123",
  "paymentReference": "INV-001"
}
```

Submitting the same `paymentReference` returns the original payment result without calling the gateway again. The SQLite database is created automatically as `payments.db`.

## Test

```powershell
dotnet test .\PaymentProcessor.sln
```

The solution uses a project-local [`NuGet.Config`](./NuGet.Config) that contains only the public NuGet.org feed.
