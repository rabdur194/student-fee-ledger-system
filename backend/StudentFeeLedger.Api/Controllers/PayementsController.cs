// Controllers/PaymentsController.cs
// PDF #9: POST /students/{id}/payments
// PDF #10: POST /payments/{id}/reversal
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api")]
public class PaymentsController : ControllerBase
{
    private readonly AppDbContext _db;

    public PaymentsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost("students/{studentId}/payments")]
    public async Task<IActionResult> TakePayment(
        int studentId,
        [FromBody] TakePaymentRequest req,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return UnprocessableEntity(new { error = "Idempotency-Key header is required" });

        var existing = await _db.Set<Payment>()
            .FirstOrDefaultAsync(p => p.IdempotencyKey == idempotencyKey);
        if (existing != null)
            return Ok(existing);

        var student = await _db.Set<Student>().FindAsync(studentId);
        if (student == null) return NotFound(new { error = "Student not found" });

        var paid = await _db.Set<Payment>()
            .Where(p => p.StudentId == studentId && !p.IsReversed)
            .SumAsync(p => p.Amount);
        var due = student.TotalPayable - paid;

        if (req.Amount <= 0)
            return UnprocessableEntity(new { error = "Amount must be > 0" });
        if (req.Amount > due)
            return UnprocessableEntity(new { error = $"Overpay: Due is {due} Tk, you tried {req.Amount} Tk" });

      TimeZoneInfo dhakaZone;
try { dhakaZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka"); }
catch { dhakaZone = TimeZoneInfo.FindSystemTimeZoneById("Bangladesh Standard Time"); }
var dhakaNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, dhakaZone);
        if (req.ReceivedAt.Date > dhakaNow.Date)
            return UnprocessableEntity(new { error = "Received date cannot be in future" });

        using var tx = await _db.Database.BeginTransactionAsync();

        var branch = await _db.Set<Branch>().FindAsync(student.BranchId);
        if (branch == null) return NotFound(new { error = "Branch not found" });

        var counter = await _db.Set<ReceiptCounter>()
            .FirstOrDefaultAsync(c => c.BranchId == student.BranchId);
        if (counter == null)
        {
            counter = new ReceiptCounter { BranchId = student.BranchId, LastSequence = 0 };
            _db.Set<ReceiptCounter>().Add(counter);
        }
        counter.LastSequence += 1;
        var receipt = $"{branch.Code}-{counter.LastSequence:D7}";

        var payment = new Payment
        {
            StudentId = studentId,
            BranchId = student.BranchId,
            Amount = req.Amount,
            ReceiptNumber = receipt,
            ReceivedAtUtc = DateTime.SpecifyKind(req.ReceivedAt.Date.AddHours(-6), DateTimeKind.Utc),
            IsReversed = false,
            IdempotencyKey = idempotencyKey
        };
        _db.Set<Payment>().Add(payment);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return Created($"/api/payments/{payment.Id}", payment);
    }

    [HttpPost("payments/{paymentId}/reversal")]
    public async Task<IActionResult> Reverse(int paymentId, [FromBody] ReverseRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Reason))
            return UnprocessableEntity(new { error = "Reason is required" });

        var payment = await _db.Set<Payment>().FindAsync(paymentId);
        if (payment == null) return NotFound(new { error = "Payment not found" });

        if (payment.IsReversed)
            return Conflict(new { error = "Payment already reversed" });

        payment.IsReversed = true;
        _db.Set<Reversal>().Add(new Reversal
        {
            PaymentId = paymentId,
            Reason = req.Reason,
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        return Ok(payment);
    }

    public record TakePaymentRequest(long Amount, DateTime ReceivedAt);
    public record ReverseRequest(string Reason);
}