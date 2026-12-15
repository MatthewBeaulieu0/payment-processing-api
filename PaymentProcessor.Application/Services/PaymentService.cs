using PaymentProcessor.Application.Contracts;
using PaymentProcessor.Application.Models;
using PaymentProcessor.Domain.Entities;
using PaymentProcessor.Domain.Enums;
using PaymentProcessor.Domain.ValueObjects;

namespace PaymentProcessor.Application.Services;

public sealed class PaymentService(
    IPaymentRepository repository,
    IPaymentGateway gateway,
    IRetryDelay retryDelay) : IPaymentService
{
    private const int MaximumAttempts = 3;

    public async Task<PaymentResponse> ProcessAsync(
        PaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (!await repository.MerchantExistsAsync(request.MerchantId, cancellationToken))
        {
            throw new ArgumentException(
                $"Merchant '{request.MerchantId}' does not exist.",
                nameof(request.MerchantId));
        }

        var payment = new Payment(
            Money.Create(request.Amount, request.Currency),
            request.MerchantId,
            request.PaymentReference);

        var (storedPayment, wasCreated) = await repository.GetOrAddAsync(payment, cancellationToken);
        if (!wasCreated)
        {
            return ToResponse(storedPayment);
        }

        for (var attemptNumber = 1; attemptNumber <= MaximumAttempts; attemptNumber++)
        {
            GatewayOutcome outcome;
            string? gatewayError = null;

            try
            {
                outcome = await gateway.ProcessAsync(
                    payment.Id,
                    payment.Amount,
                    payment.Currency,
                    payment.MerchantId,
                    cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                outcome = GatewayOutcome.Timeout;
                gatewayError = exception.Message;
            }

            if (outcome == GatewayOutcome.Timeout)
            {
                if (attemptNumber == MaximumAttempts)
                {
                    var attempt = payment.RecordAttempt(
                        attemptNumber,
                        GatewayOutcome.Failure,
                        gatewayError ?? "The payment gateway timed out after all retries.");
                    await repository.AddAttemptAsync(attempt, cancellationToken);
                    await repository.SaveChangesAsync(cancellationToken);
                    break;
                }

                var timeoutAttempt = payment.RecordAttempt(
                    attemptNumber,
                    outcome,
                    gatewayError ?? "The payment gateway timed out.");
                await repository.AddAttemptAsync(timeoutAttempt, cancellationToken);
                await repository.SaveChangesAsync(cancellationToken);
                await retryDelay.DelayAsync(attemptNumber, cancellationToken);
                continue;
            }

            var completedAttempt = payment.RecordAttempt(
                attemptNumber,
                outcome,
                outcome == GatewayOutcome.Failure ? "The payment gateway rejected the payment." : null);
            await repository.AddAttemptAsync(completedAttempt, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
            break;
        }

        return ToResponse(payment);
    }

    private static PaymentResponse ToResponse(Payment payment) =>
        new(
            payment.Id,
            payment.Amount,
            payment.Currency,
            payment.MerchantId,
            payment.PaymentReference,
            payment.Status,
            payment.FailureReason,
            payment.Attempts.Count);
}
