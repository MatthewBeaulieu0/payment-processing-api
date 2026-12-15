using Moq;
using Microsoft.Extensions.Logging.Abstractions;
using PaymentProcessor.Application.Contracts;
using PaymentProcessor.Application.Models;
using PaymentProcessor.Application.Services;
using PaymentProcessor.Domain.Entities;
using PaymentProcessor.Domain.Enums;
using PaymentProcessor.Domain.ValueObjects;

namespace PaymentProcessor.Application.Tests;

public sealed class PaymentServiceTests
{
    [Fact]
    public async Task ProcessAsync_WhenReferenceWasAlreadyProcessed_ReturnsOriginalPayment()
    {
        var existing = new Payment(Money.Create(100.50m, "CAD"), "M001", "INV-001");
        existing.RecordAttempt(1, GatewayOutcome.Success);

        var repository = new Mock<IPaymentRepository>();
        repository
            .Setup(x => x.MerchantExistsAsync("M001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repository
            .Setup(x => x.GetOrAddAsync(It.IsAny<Payment>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((existing, false));

        var gateway = new Mock<IPaymentGateway>();
        var retryDelay = new Mock<IRetryDelay>();
        var service = new PaymentService(
            repository.Object,
            gateway.Object,
            retryDelay.Object,
            NullLogger<PaymentService>.Instance);

        var result = await service.ProcessAsync(CreateRequest(), CancellationToken.None);

        Assert.Equal(existing.Id, result.Id);
        Assert.Equal(PaymentStatus.Completed, result.Status);
        Assert.Equal(1, result.AttemptCount);
        gateway.VerifyNoOtherCalls();
        repository.Verify(x => x.GetOrAddAsync(
            It.IsAny<Payment>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_WhenGatewayTimesOut_RetriesWithBackoff()
    {
        var repository = new Mock<IPaymentRepository>();
        repository
            .Setup(x => x.MerchantExistsAsync("M001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        SetupSuccessfulCreation(repository);
        var gateway = new Mock<IPaymentGateway>();
        gateway
            .SetupSequence(x => x.ProcessAsync(
                It.IsAny<Guid>(),
                100.50m,
                "CAD",
                "M001",
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GatewayOutcome.Timeout)
            .ReturnsAsync(GatewayOutcome.Success);

        var retryDelay = new Mock<IRetryDelay>();
        var service = new PaymentService(
            repository.Object,
            gateway.Object,
            retryDelay.Object,
            NullLogger<PaymentService>.Instance);

        var result = await service.ProcessAsync(CreateRequest(), CancellationToken.None);

        Assert.Equal(PaymentStatus.Completed, result.Status);
        Assert.Equal(2, result.AttemptCount);
        gateway.Verify(x => x.ProcessAsync(
            It.IsAny<Guid>(), 100.50m, "CAD", "M001", It.IsAny<CancellationToken>()), Times.Exactly(2));
        retryDelay.Verify(x => x.DelayAsync(1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessAsync_WhenGatewayTimesOutThreeTimes_ReturnsFailedPayment()
    {
        var repository = new Mock<IPaymentRepository>();
        repository
            .Setup(x => x.MerchantExistsAsync("M001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        SetupSuccessfulCreation(repository);
        var gateway = new Mock<IPaymentGateway>();
        gateway
            .Setup(x => x.ProcessAsync(
                It.IsAny<Guid>(),
                It.IsAny<decimal>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(GatewayOutcome.Timeout);

        var retryDelay = new Mock<IRetryDelay>();
        var service = new PaymentService(
            repository.Object,
            gateway.Object,
            retryDelay.Object,
            NullLogger<PaymentService>.Instance);

        var result = await service.ProcessAsync(CreateRequest(), CancellationToken.None);

        Assert.Equal(PaymentStatus.Failed, result.Status);
        Assert.Equal(3, result.AttemptCount);
        gateway.Verify(x => x.ProcessAsync(
            It.IsAny<Guid>(), It.IsAny<decimal>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));
        retryDelay.Verify(x => x.DelayAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    private static PaymentRequest CreateRequest() =>
        new(100.50m, "cad", "M001", "INV-001");

    [Fact]
    public async Task ProcessAsync_WhenMerchantDoesNotExist_ThrowsArgumentException()
    {
        var repository = new Mock<IPaymentRepository>();
        repository
            .Setup(x => x.MerchantExistsAsync("M999", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var service = new PaymentService(
            repository.Object,
            Mock.Of<IPaymentGateway>(),
            Mock.Of<IRetryDelay>(),
            NullLogger<PaymentService>.Instance);

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ProcessAsync(
                new PaymentRequest(100.50m, "CAD", "M999", "INV-999"),
                CancellationToken.None));

        Assert.Equal("MerchantId", exception.ParamName);
    }

    private static void SetupSuccessfulCreation(Mock<IPaymentRepository> repository)
    {
        repository
            .Setup(x => x.GetOrAddAsync(It.IsAny<Payment>(), It.IsAny<CancellationToken>()))
            .Returns<Payment, CancellationToken>((payment, _) => Task.FromResult((payment, true)));
    }
}
