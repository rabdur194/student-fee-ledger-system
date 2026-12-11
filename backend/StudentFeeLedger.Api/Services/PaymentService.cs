// Services/PaymentService.cs
// The money service. Most critical file in the project.

using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Services;

public class PaymentService
{
    private readonly AppDbContext _db;
    private readonly RedisCacheService _cache;

    public PaymentService(AppDbContext db, RedisCacheService cache)
    {
        _db = db;
        _cache = cache;
    }

    public async Task<TakePaymentResponse> TakePaymentAsync(TakePaymentRequest request)
    {
        // --- RULE 1: Idempotency check FIRST ---
        // If frontend retried with same key, return SAME payment.
        // This stops double-click / network retry from creating 2 payments.
        var existing = await _db.Payments
            .FirstOrDefaultAsync(p => p.IdempotencyKey == request.IdempotencyKey);

        if (existing != null)
        {
            // Calculate remaining due to return in response
            var dueForExisting = await CalculateDueAsync(existing.StudentId);
            return new TakePaymentResponse(
                existing.Id,
                existing.StudentId,
                existing.Amount,
                existing.ReceiptNumber,
                dueForExisting,
                existing.ReceivedAtUtc
            );
        }

        // --- RULE 2: Validate amount ---
        if (request.Amount <= 0)
            throw new ArgumentException("Payment amount must be greater than 0.");

        // --- RULE 3: Find student ---
        var student = await _db.Students
            .FirstOrDefaultAsync(s => s.Id == request.StudentId);

        if (student == null)
            throw new ArgumentException("Student not found.");

        // --- RULE 4: Validate ReceivedAt ---
        // If frontend didn't send a date, use now (UTC).
        var receivedAtUtc = request.ReceivedAtUtc ?? DateTime.UtcNow;

        // Future date? Reject. Allow 1 minute clock skew.
        if (receivedAtUtc > DateTime.UtcNow.AddMinutes(1))
            throw new ArgumentException("ReceivedAt cannot be in the future.");

        // --- RULE 5: Calculate Due ---
        // Due = TotalPayable - Sum of all VALID payments (IsReversed = false)
        // Reversed payments are NOT counted, because they were undone.
        var due = await CalculateDueAsync(student.Id);

        if (request.Amount > due)
            throw new InvalidOperationException(
                $"Payment {request.Amount} exceeds due {due}. Overpayment is not allowed.");

        // --- RULE 6: Transaction + Receipt Counter Lock ---
        // We start a transaction: "Either ALL of this succeeds, or NOTHING does."
        // Inside it, we lock the ReceiptCounter row with FOR UPDATE.
        // FOR UPDATE = "Nobody else can touch this row until I finish."
        // This is how 2 cashiers at same branch get different receipt numbers.
        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            // Lock the counter row for this branch.
            // FromSqlRaw lets us write raw SQL for the lock. EF can't do FOR UPDATE alone.
            var counters = await _db.ReceiptCounters
                .FromSqlRaw("SELECT * FROM \"ReceiptCounters\" WHERE \"BranchId\" = {0} FOR UPDATE", request.BranchId)
                .ToListAsync();

            var counter = counters.FirstOrDefault();

            // First payment for this branch? Create counter row starting at 0.
            if (counter == null)
            {
                counter = new ReceiptCounter
                {
                    BranchId = request.BranchId,
                    LastSequence = 0
                };
                _db.ReceiptCounters.Add(counter);
                await _db.SaveChangesAsync();
                // Re-lock it: we just created it, now lock it for this transaction.
                // Simpler: we already have it in memory, and transaction protects us.
            }

            // Next number = Last + 1
            var nextSeq = counter.LastSequence + 1;

            // Get branch code: e.g. "003"
            // We need branch to format receipt: "003-000006"
            var branch = await _db.Branches
                .FirstOrDefaultAsync(b => b.Id == request.BranchId);

            if (branch == null)
                throw new ArgumentException("Branch not found.");

            // Format: BranchCode (3 digits) + "-" + Sequence (6 digits, zero-padded)
            // Example: "003" + "-" + "000006" = "003-000006"
            var receiptNumber = $"{branch.Code}-{nextSeq:D6}";

            // Create payment
            var payment = new Payment
            {
                StudentId = student.Id,
                BranchId = request.BranchId,
                Amount = request.Amount,
                ReceiptNumber = receiptNumber,
                ReceivedAtUtc = receivedAtUtc,
                IsReversed = false,
                IdempotencyKey = request.IdempotencyKey
            };

            _db.Payments.Add(payment);

            // Update counter in SAME transaction
            counter.LastSequence = nextSeq;

            await _db.SaveChangesAsync();

            // Commit = "Make it real." If we didn't commit, nothing is saved.
            await transaction.CommitAsync();
            // Money changed, so old Due Report in Redis is now wrong. Deleting it.
await _cache.RemoveByPrefixAsync("due:");

            var remainingDue = due - request.Amount;

            return new TakePaymentResponse(
                payment.Id,
                payment.StudentId,
                payment.Amount,
                payment.ReceiptNumber,
                remainingDue,
                payment.ReceivedAtUtc
            );
        }
        catch
        {
            // If anything failed, rollback = "Undo everything."
            // Counter NOT incremented, payment NOT created. No gap in receipts.
            await transaction.RollbackAsync();
            throw;
        }
    }

    // Helper: Calculate Due for a student
    // Due = TotalPayable - Sum(Valid Payments)
    private async Task<long> CalculateDueAsync(int studentId)
    {
        var student = await _db.Students
            .FirstOrDefaultAsync(s => s.Id == studentId);

        if (student == null)
            return 0;

        var paid = await _db.Payments
            .Where(p => p.StudentId == studentId && !p.IsReversed)
            .SumAsync(p => (long?)p.Amount) ?? 0;

        return student.TotalPayable - paid;
    }
}