using Microsoft.AspNetCore.Mvc;
using PaymentProcessor.Application.Contracts;
using PaymentProcessor.Application.Models;

namespace PaymentProcessor.Api.Controllers;

[ApiController]
[Route("payments")]
public sealed class PaymentsController(IPaymentService paymentService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaymentResponse>> ProcessPayment(
        [FromBody] PaymentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await paymentService.ProcessAsync(request, cancellationToken);
            return Ok(response);
        }
        catch (ArgumentException exception)
        {
            ModelState.AddModelError(exception.ParamName ?? "request", exception.Message);
            return ValidationProblem(ModelState);
        }
    }
}
