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

        await ValidateMerchantAsync(request, cancellationToken);

        var payment = CreatePayment(request);
        var (storedPayment, wasCreated) = await GetOrCreatePaymentAsync(payment, cancellationToken);
        if (!wasCreated)
        {
            return ToResponse(storedPayment);
        }

        await ProcessGatewayAttemptsAsync(payment, cancellationToken);
        return ToResponse(payment);
    }

    private async Task ValidateMerchantAsync(
        PaymentRequest request,
        CancellationToken cancellationToken)
    {
        if (await repository.MerchantExistsAsync(request.MerchantId, cancellationToken))
        {
            return;
        }

        logger.LogWarning(
            "Rejected payment {PaymentReference}: merchant {MerchantId} does not exist",
            request.PaymentReference,
            request.MerchantId);

        throw new ArgumentException(
            $"Merchant '{request.MerchantId}' does not exist.",
            nameof(request));
    }

    private static Payment CreatePayment(PaymentRequest request) =>
        new(
            Money.Create(request.Amount, request.Currency),
            request.MerchantId,
            request.PaymentReference);

    private async Task<(Payment Payment, bool WasCreated)> GetOrCreatePaymentAsync(
        Payment payment,
        CancellationToken cancellationToken)
    {
        var result = await repository.GetOrAddAsync(payment, cancellationToken);
        if (!result.WasCreated)
        {
            logger.LogInformation(
                "Returning existing payment {PaymentId} for reference {PaymentReference}",
                result.Payment.Id,
                result.Payment.PaymentReference);
        }

        return result;
    }

    private async Task ProcessGatewayAttemptsAsync(
        Payment payment,
        CancellationToken cancellationToken)
    {
        for (var attemptNumber = 1; attemptNumber <= MaximumAttempts; attemptNumber++)
        {
            var finished = await ProcessGatewayAttemptAsync(
                payment,
                attemptNumber,
                cancellationToken);

            if (finished)
            {
                return;
            }
        }
    }

    private async Task<bool> ProcessGatewayAttemptAsync(
        Payment payment,
        int attemptNumber,
        CancellationToken cancellationToken)
    {
        var (outcome, errorMessage) = await CallGatewayAsync(
            payment,
            attemptNumber,
            cancellationToken);

        if (outcome == GatewayOutcome.Timeout)
        {
            return await HandleTimeoutAsync(
                payment,
                attemptNumber,
                errorMessage,
                cancellationToken);
        }

        await RecordAttemptAsync(
            payment,
            attemptNumber,
            outcome,
            outcome == GatewayOutcome.Failure
                ? "The payment gateway rejected the payment."
                : null,
            cancellationToken);

        logger.LogInformation(
            "Payment {PaymentId} finished with status {PaymentStatus} on attempt {AttemptNumber}",
            payment.Id,
            payment.Status,
            attemptNumber);

        return true;
    }

    private async Task<(GatewayOutcome Outcome, string? ErrorMessage)> CallGatewayAsync(
        Payment payment,
        int attemptNumber,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Calling payment gateway for payment {PaymentId}, attempt {AttemptNumber}",
            payment.Id,
            attemptNumber);

        try
        {
            var outcome = await gateway.ProcessAsync(
                payment.Id,
                payment.Amount,
                payment.Currency,
                payment.MerchantId,
                cancellationToken);

            return (outcome, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Payment gateway threw an exception for payment {PaymentId}, attempt {AttemptNumber}",
                payment.Id,
                attemptNumber);

            return (GatewayOutcome.Timeout, exception.Message);
        }
    }

    private async Task<bool> HandleTimeoutAsync(
        Payment payment,
        int attemptNumber,
        string? errorMessage,
        CancellationToken cancellationToken)
    {
        if (attemptNumber == MaximumAttempts)
        {
            await RecordAttemptAsync(
                payment,
                attemptNumber,
                GatewayOutcome.Failure,
                errorMessage ?? "The payment gateway timed out after all retries.",
                cancellationToken);

            logger.LogWarning(
                "Payment {PaymentId} failed after {AttemptNumber} timeout attempts",
                payment.Id,
                attemptNumber);

            return true;
        }

        await RecordAttemptAsync(
            payment,
            attemptNumber,
            GatewayOutcome.Timeout,
            errorMessage ?? "The payment gateway timed out.",
            cancellationToken);

        logger.LogWarning(
            "Payment {PaymentId} timed out on attempt {AttemptNumber}; retrying",
            payment.Id,
            attemptNumber);

        await retryDelay.DelayAsync(attemptNumber, cancellationToken);
        return false;
    }

    private async Task RecordAttemptAsync(
        Payment payment,
        int attemptNumber,
        GatewayOutcome outcome,
        string? errorMessage,
        CancellationToken cancellationToken)
    {
        var attempt = payment.RecordAttempt(attemptNumber, outcome, errorMessage);
        await repository.AddAttemptAsync(attempt, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);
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
