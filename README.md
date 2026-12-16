# Payment Processing API

A .NET 10 ASP.NET Core API that demonstrates durable payment processing with idempotency, retries, and a simulated payment gateway.

The solution is designed to show the reliability concerns in the technical assignment without introducing an external payment provider or database server.

## Features

- One `POST /payments` endpoint
- Domain-driven project boundaries
- Repository pattern with EF Core
- SQLite persistence
- Unique payment-reference idempotency
- Concurrent duplicate-request handling
- Three-attempt retry strategy for gateway timeouts
- Exponential backoff
- Payment and attempt history
- Seeded merchants (`M001` through `M005`)
- Request validation
- Swagger/OpenAPI documentation
- Structured payment lifecycle logging with correlation IDs
- Separate application, infrastructure, and API tests

## Architecture

| Project | Responsibility |
| --- | --- |
| `PaymentProcessor.Domain` | Payment aggregate, attempts, merchant entity, statuses, and money value object |
| `PaymentProcessor.Application` | Payment use case, DTOs, and repository/gateway abstractions |
| `PaymentProcessor.Infrastructure` | EF Core SQLite persistence, repository implementation, retry delay, and simulated gateway |
| `PaymentProcessor.Api` | ASP.NET Core host and the single `PaymentsController` |
| `PaymentProcessor.Tests/PaymentProcessor.Application.Tests` | Application behavior, retry, and validation tests |
| `PaymentProcessor.Tests/PaymentProcessor.Infrastructure.Tests` | SQLite repository and merchant tests |
| `PaymentProcessor.Tests/PaymentProcessor.Api.Tests` | Controller tests |

The domain does not depend on ASP.NET Core, EF Core, or SQLite. Infrastructure is isolated behind application interfaces.

### Repository pattern

The application uses [`IPaymentRepository`](./PaymentProcessor.Application/Contracts/IPaymentRepository.cs) to access persisted payment data without depending on EF Core.

The flow is:

1. `PaymentService` calls `IPaymentRepository`.
2. `EfPaymentRepository` implements the interface using `PaymentDbContext`.
3. EF Core translates repository operations into SQLite queries and commands.
4. Dependency injection connects the interface to the implementation in `Program.cs`.

This keeps business orchestration independent from database technology and makes application behavior easier to test with mocks.

The repository is intentionally scoped to this payment workflow. It includes merchant lookup, payment idempotency, payment creation, and attempt persistence rather than exposing a generic CRUD repository.

## Prerequisites

- .NET 10 SDK
- No external database or payment service is required

## Run locally

From the repository root:

```powershell
dotnet restore .\PaymentProcessor.sln
dotnet run --project .\PaymentProcessor.Api\PaymentProcessor.Api.csproj
```

Open:

```text
http://localhost:5147/swagger
```

The API creates `PaymentProcessor.Api/payments.db` automatically and seeds merchants `M001` through `M005`.

When running in the Development environment, startup deletes and recreates the database so local demonstrations always start with no payments or attempts. Other environments preserve existing database data.

## Create a payment

Send:

```http
POST /payments
Content-Type: application/json
```

```json
{
  "amount": 100.50,
  "currency": "CAD",
  "merchantId": "M001",
  "paymentReference": "INV-001"
}
```

Swagger pre-fills the request with these values.

### Validation

The API rejects requests when:

- `amount` is not positive
- `amount` has more than two decimal places
- `currency` is not a three-letter code
- `merchantId` is empty or does not exist
- `paymentReference` is empty
- `merchantId` or `paymentReference` exceeds 100 characters

Unknown merchants return HTTP `400 Bad Request`.

## Idempotency

`paymentReference` is the idempotency key.

- A new reference creates and processes a payment.
- Repeating the same reference returns the original payment result.
- The gateway is not called again for an existing reference.
- Concurrent requests with the same reference resolve to the same payment ID.

The API returns `200 OK` for both a newly processed payment and an existing idempotent request. The response body contains the payment status and attempt count.

## Logging

The API logs payment creation, gateway attempts, retries, final outcomes, and idempotent requests.

Clients can provide an `X-Correlation-ID` header. If omitted, the API generates one and returns it in the response headers. The correlation ID appears in all payment log messages for that request.

EF Core SQL command logging is reduced to warnings so normal API runs remain concise.

## Simulated gateway

The gateway produces a random result:

- 70% success
- 20% failure
- 10% timeout

Timeouts are retried up to three attempts using exponential backoff:

1. 100 ms
2. 200 ms
3. Final failure

Every attempt is stored in SQLite.

## Payment statuses

The response `status` value is:

- `0` — Pending
- `1` — Completed
- `2` — Failed

The response also includes `failureReason` and `attemptCount`.

## Run tests

```powershell
dotnet test .\PaymentProcessor.sln
```

The test projects cover:

- Idempotency and concurrent duplicate references
- Retry and failure behavior
- Request validation
- SQLite persistence
- Seeded merchant lookup
- Controller responses

## Package source

The project-level [`NuGet.Config`](./NuGet.Config) uses only the public NuGet.org feed.

## Generated files

The repository ignores:

- `bin/`
- `obj/`
- SQLite database files
- Local SDK and NuGet cache directories
