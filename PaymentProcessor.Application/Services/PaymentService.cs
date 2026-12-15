using Microsoft.Extensions.Logging;
using PaymentProcessor.Application.Contracts;
using PaymentProcessor.Application.Models;
using PaymentProcessor.Domain.Entities;
using PaymentProcessor.Domain.Enums;
using PaymentProcessor.Domain.ValueObjects;

namespace PaymentProcessor.Application.Services;

public sealed class PaymentService(
    IPaymentRepository repository,
    IPaymentGateway gateway,
    IRetryDelay retryDelay,
    ILogger<PaymentService> logger) : IPaymentService
{
    private const int MaximumAttempts = 3;

    public async Task<PaymentResponse> ProcessAsync(
        PaymentRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Processing payment {PaymentReference} for merchant {MerchantId}",
            request.PaymentReference,
            request.MerchantId);

        if (!await repository.MerchantExistsAsync(request.MerchantId, cancellationToken))
        {
            logger.LogWarning(
                "Rejected payment {PaymentReference}: merchant {MerchantId} does not exist",
                request.PaymentReference,
                request.MerchantId);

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
            logger.LogInformation(
                "Returning existing payment {PaymentId} for reference {PaymentReference}",
                storedPayment.Id,
                request.PaymentReference);

            return ToResponse(storedPayment);
        }

        for (var attemptNumber = 1; attemptNumber <= MaximumAttempts; attemptNumber++)
        {
            GatewayOutcome outcome;
            string? gatewayError = null;

            try
            {
                logger.LogInformation(
                    "Calling payment gateway for payment {PaymentId}, attempt {AttemptNumber}",
                    payment.Id,
                    attemptNumber);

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
                logger.LogError(
                    exception,
                    "Payment gateway threw an exception for payment {PaymentId}, attempt {AttemptNumber}",
                    payment.Id,
                    attemptNumber);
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
                    logger.LogWarning(
                        "Payment {PaymentId} failed after {AttemptNumber} timeout attempts",
                        payment.Id,
                        attemptNumber);
                    break;
                }

                var timeoutAttempt = payment.RecordAttempt(
                    attemptNumber,
                    outcome,
                    gatewayError ?? "The payment gateway timed out.");
                await repository.AddAttemptAsync(timeoutAttempt, cancellationToken);
                await repository.SaveChangesAsync(cancellationToken);
                logger.LogWarning(
                    "Payment {PaymentId} timed out on attempt {AttemptNumber}; retrying",
                    payment.Id,
                    attemptNumber);
                await retryDelay.DelayAsync(attemptNumber, cancellationToken);
                continue;
            }

            var completedAttempt = payment.RecordAttempt(
                attemptNumber,
                outcome,
                outcome == GatewayOutcome.Failure ? "The payment gateway rejected the payment." : null);
            await repository.AddAttemptAsync(completedAttempt, cancellationToken);
            await repository.SaveChangesAsync(cancellationToken);
            logger.LogInformation(
                "Payment {PaymentId} finished with status {PaymentStatus} on attempt {AttemptNumber}",
                payment.Id,
                payment.Status,
                attemptNumber);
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
