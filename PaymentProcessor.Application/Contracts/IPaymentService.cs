using PaymentProcessor.Application.Models;

namespace PaymentProcessor.Application.Contracts;

public interface IPaymentService
{
    Task<PaymentResponse> ProcessAsync(
        PaymentRequest request,
        CancellationToken cancellationToken);
}
