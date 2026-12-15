using Microsoft.AspNetCore.Mvc;
using Moq;
using PaymentProcessor.Api.Controllers;
using PaymentProcessor.Application.Contracts;
using PaymentProcessor.Application.Models;
using PaymentProcessor.Domain.Enums;

namespace PaymentProcessor.Api.Tests;

public sealed class PaymentsControllerTests
{
    [Fact]
    public async Task ProcessPayment_WhenRequestSucceeds_ReturnsOkWithResponse()
    {
        var request = new PaymentRequest(100.50m, "CAD", "M123", "INV-001");
        var response = new PaymentResponse(
            Guid.NewGuid(),
            request.Amount,
            request.Currency,
            request.MerchantId,
            request.PaymentReference,
            PaymentStatus.Completed,
            null,
            1);

        var paymentService = new Mock<IPaymentService>();
        paymentService
            .Setup(x => x.ProcessAsync(request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var controller = new PaymentsController(paymentService.Object);

        var result = await controller.ProcessPayment(request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(response, okResult.Value);
    }
}
