// Controllers/PaymentsController.cs

using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly PaymentService _payments;
    private readonly ReversalService _reversals;

    public PaymentsController(PaymentService payments, ReversalService reversals)
    {
        _payments = payments;
        _reversals = reversals;
    }

    // POST /api/payments
    // Header: Idempotency-Key: <uuid>
    // Body: { StudentId, BranchId, Amount, ReceivedAtUtc }
    [HttpPost]
    public async Task<IActionResult> TakePayment([FromBody] TakePaymentRequest request)
    {
        // Read Idempotency-Key from HEADER, not body.
        // Why header? Spec says frontend sends Idempotency-Key header.
        // If frontend forgot it, generate one? No - we REQUIRE it.
        // If no header, we return 400 and tell frontend to send it.
        if (!Request.Headers.TryGetValue("Idempotency-Key", out var keyValues))
        {
            return BadRequest(new { error = "Idempotency-Key header is required." });
        }

        var key = keyValues.ToString();
        if (string.IsNullOrWhiteSpace(key))
            return BadRequest(new { error = "Idempotency-Key header is required." });

        // Create a new request with the key from header.
        // 'with' = copy the request, but change IdempotencyKey. Records support 'with'.
        var requestWithKey = request with { IdempotencyKey = key };

        try
        {
            var result = await _payments.TakePaymentAsync(requestWithKey);
            return Created($"/api/payments/{result.PaymentId}", result);
        }
        catch (InvalidOperationException ex)
        {
            // Overpayment, etc.
            return UnprocessableEntity(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return UnprocessableEntity(new { error = ex.Message });
        }
    }

    // POST /api/payments/reverse
    // Header: Idempotency-Key: <uuid>
    // Body: { PaymentId, Reason }
    [HttpPost("reverse")]
    public async Task<IActionResult> Reverse([FromBody] ReversePaymentRequest request)
    {
        if (!Request.Headers.TryGetValue("Idempotency-Key", out var keyValues))
            return BadRequest(new { error = "Idempotency-Key header is required." });

        var requestWithKey = request with { IdempotencyKey = keyValues.ToString() };

        try
        {
            var result = await _reversals.ReverseAsync(requestWithKey);
            return Ok(result); // 200 OK, because we didn't create a new payment, we reversed one.
        }
        catch (ArgumentException ex)
        {
            return UnprocessableEntity(new { error = ex.Message });
        }
    }
}