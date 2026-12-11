// Services/ReversalService.cs
// Reversal = Undo, NOT delete. Payment stays in DB with IsReversed = true.
// Audit trail is preserved. Receipt number is NEVER reused.

using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Services;

public class ReversalService
{
    private readonly AppDbContext _db;
    private readonly RedisCacheService _cache;

    public ReversalService(AppDbContext db, RedisCacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<ReversePaymentResponse> ReverseAsync(ReversePaymentRequest request)
    {
        // RULE 1: Reason is required. No "just reverse it".
        if (string.IsNullOrWhiteSpace(request.Reason))
            throw new ArgumentException("Reversal reason is required.");

        // RULE 2: Idempotency - same key = same reversal, don't reverse twice.
        // We check by finding a Reversal whose Payment's IdempotencyKey matches?
        // Simpler: check if this payment already has a Reversal.
        // The IdempotencyKey for reversal is stored on the Reversal? We store it on Payment's reversal check below.
        // For now, we use the Payment's IdempotencyKey approach: if payment already reversed, return existing reversal.
        var payment = await _db.Payments
            .FirstOrDefaultAsync(p => p.Id == request.PaymentId);

        if (payment == null)
            throw new ArgumentException("Payment not found.");

        // RULE 3: Cannot reverse twice.
        if (payment.IsReversed)
        {
            var existingReversal = await _db.Reversals
                .FirstOrDefaultAsync(r => r.PaymentId == payment.Id);

            // Calculate new due (which is now higher, because payment is undone)
            var dueAfter = await CalculateDueAsync(payment.StudentId);

            return new ReversePaymentResponse(
                payment.Id,
                existingReversal?.Id ?? 0,
                payment.Amount,
                dueAfter
            );
        }

        // RULE 4: Create Reversal + mark Payment as reversed, in ONE transaction.
        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            payment.IsReversed = true;

            var reversal = new Reversal
            {
                PaymentId = payment.Id,
                Reason = request.Reason,
                CreatedAtUtc = DateTime.UtcNow // Always UTC in DB
            };

            _db.Reversals.Add(reversal);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

// Money changed (reversal), old Due Report is wrong. Deleting it it.
await _cache.RemoveByPrefixAsync("due:");

            var newDue = await CalculateDueAsync(payment.StudentId);

            return new ReversePaymentResponse(
                payment.Id,
                reversal.Id,
                payment.Amount,
                newDue
            );
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task<long> CalculateDueAsync(int studentId)
    {
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == studentId);
        if (student == null) return 0;

        var paid = await _db.Payments
            .Where(p => p.StudentId == studentId && !p.IsReversed)
            .SumAsync(p => (long?)p.Amount) ?? 0;

        return student.TotalPayable - paid;
    }
}