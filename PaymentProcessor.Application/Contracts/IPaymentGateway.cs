using PaymentProcessor.Domain.Enums;

namespace PaymentProcessor.Application.Contracts;

public interface IPaymentGateway
{
    Task<GatewayOutcome> ProcessAsync(
        Guid paymentId,
        decimal amount,
        string currency,
        string merchantId,
        CancellationToken cancellationToken);
}
