// Services/ReportService.cs
// Reports are READ-ONLY. They never change data.

using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Services;

public record CollectionReportItem(
    string BranchName,
    long TotalCollected,
    int PaymentCount
);

public record DueReportItem(
    int StudentId,
    string StudentName,
    string Mobile,
    string BranchName,
    long TotalPayable,
    long TotalPaid,
    long Due
);

public record InvoiceResponse(
    int StudentId,
    string StudentName,
    string Mobile,
    long TotalFee,
    long TotalDiscount,
    long TotalPayable,
    long TotalPaid,
    long Due,
    List<InvoicePayment> Payments
);

public record InvoicePayment(
    string ReceiptNumber,
    long Amount,
    DateTime ReceivedAtUtc,
    bool IsReversed,
    string? ReversalReason
);

public class ReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    // Collection Report: "How much collected on a Dhaka day?"
    // Example: date = 2026-12-10 (Dhaka date)
    // We convert Dhaka day -> UTC range, then query.
    // Why? DB stores UTC. 2026-12-10 in Dhaka = 2026-12-09 18:00 UTC to 2026-12-10 18:00 UTC.
    public async Task<List<CollectionReportItem>> GetCollectionReportAsync(DateOnly dhakaDate, int? branchId = null)
    {
        // Dhaka day start: 00:00 Dhaka = 18:00 previous day UTC (UTC+6)
        // We use DhakaClock to convert correctly, including DST (Bangladesh has no DST, but code is safe).
        var dhakaZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka");
        // On Windows, fallback:
        // TimeZoneInfo.FindSystemTimeZoneById("Bangladesh Standard Time") - handled in DhakaClock, but here we do simple:
        // For this project, we calculate UTC range as: Dhaka 00:00 -> UTC, Dhaka 23:59 -> UTC
        DateTime dhakaStart = dhakaDate.ToDateTime(TimeOnly.MinValue);
        DateTime dhakaEnd = dhakaDate.ToDateTime(TimeOnly.MaxValue);

        DateTime utcStart;
        DateTime utcEnd;
        try
        {
            utcStart = TimeZoneInfo.ConvertTimeToUtc(dhakaStart, dhakaZone);
            utcEnd = TimeZoneInfo.ConvertTimeToUtc(dhakaEnd, dhakaZone);
        }
        catch
        {
            var winZone = TimeZoneInfo.FindSystemTimeZoneById("Bangladesh Standard Time");
            utcStart = TimeZoneInfo.ConvertTimeToUtc(dhakaStart, winZone);
            utcEnd = TimeZoneInfo.ConvertTimeToUtc(dhakaEnd, winZone);
        }

        // Query: Valid payments (not reversed) where ReceivedAtUtc is in range
        // AND Reversal does NOT count on payment day, it counts on reversal day.
        // Spec: Collection = payments received that day MINUS reversals created that day.
        // Simpler and correct for this spec: Sum payments - Sum reversals, both filtered by their own date.
        var query = _db.Payments
            .Where(p => !p.IsReversed || true) // We handle reversals separately below
            .AsQueryable();

        // For MVP, we use this rule from spec:
        // Collection for day = Sum of payments RECEIVED that day (valid only)
        //                        - Sum of reversals CREATED that day
        // We do it in 2 queries for clarity.

        var paymentsQuery = _db.Payments
            .Where(p => !p.IsReversed && p.ReceivedAtUtc >= utcStart && p.ReceivedAtUtc <= utcEnd);

        if (branchId.HasValue)
            paymentsQuery = paymentsQuery.Where(p => p.BranchId == branchId.Value);

      var payments = await paymentsQuery.ToListAsync();

        // Reversals created that day: need to subtract them
        var reversalsQuery = _db.Reversals
            .Where(r => r.CreatedAtUtc >= utcStart && r.CreatedAtUtc <= utcEnd);

        var reversals = await reversalsQuery.ToListAsync();
        var reversedPaymentIds = reversals.Select(r => r.PaymentId).ToList();
        var reversedPayments = await _db.Payments
            .Where(p => reversedPaymentIds.Contains(p.Id))
            .ToListAsync();

        // Group by branch
        var branches = await _db.Branches.ToListAsync();
        var result = new List<CollectionReportItem>();

        foreach (var branch in branches)
        {
            if (branchId.HasValue && branch.Id != branchId.Value) continue;

            var branchPayments = payments.Where(p => p.BranchId == branch.Id).ToList();
            var branchReversed = reversedPayments.Where(p => p.BranchId == branch.Id).ToList();

            long total = branchPayments.Sum(p => p.Amount) - branchReversed.Sum(p => p.Amount);
            int count = branchPayments.Count; // Count of payments received

            result.Add(new CollectionReportItem(branch.Name, total, count));
        }

        return result;
    }

    // Due Report: Who still owes?
    public async Task<List<DueReportItem>> GetDueReportAsync(int? branchId = null, int? programId = null)
    {
        var studentsQuery = _db.Students.AsQueryable();
        if (branchId.HasValue) studentsQuery = studentsQuery.Where(s => s.BranchId == branchId.Value);
        if (programId.HasValue) studentsQuery = studentsQuery.Where(s => s.ProgramId == programId.Value);

        var students = await studentsQuery.ToListAsync();
        var branches = await _db.Branches.ToDictionaryAsync(b => b.Id, b => b.Name);

        var result = new List<DueReportItem>();
        foreach (var student in students)
        {
            var paid = await _db.Payments
                .Where(p => p.StudentId == student.Id && !p.IsReversed)
                .SumAsync(p => (long?)p.Amount) ?? 0;

            var due = student.TotalPayable - paid;
            if (due <= 0) continue; // Only show students who still owe

            result.Add(new DueReportItem(
                student.Id,
                student.Name,
                student.Mobile,
                branches.TryGetValue(student.BranchId, out var bName) ? bName : "",
                student.TotalPayable,
                paid,
                due
            ));
        }

        // Sort: Highest due first
        return result.OrderByDescending(r => r.Due).ToList();
    }

    // Invoice: Full history for one student
    public async Task<InvoiceResponse?> GetInvoiceAsync(int studentId)
    {
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == studentId);
        if (student == null) return null;

        var payments = await _db.Payments
            .Where(p => p.StudentId == studentId)
            .OrderBy(p => p.ReceivedAtUtc)
            .ToListAsync();

        var reversals = await _db.Reversals
            .Where(r => payments.Select(p => p.Id).Contains(r.PaymentId))
            .ToDictionaryAsync(r => r.PaymentId, r => r.Reason);

        var paid = payments.Where(p => !p.IsReversed).Sum(p => p.Amount);
        var due = student.TotalPayable - paid;

        var invoicePayments = payments.Select(p => new InvoicePayment(
            p.ReceiptNumber,
            p.Amount,
            p.ReceivedAtUtc,
            p.IsReversed,
            reversals.TryGetValue(p.Id, out var reason) ? reason : null
        )).ToList();

        return new InvoiceResponse(
            student.Id,
            student.Name,
            student.Mobile,
            student.TotalFee,
            student.TotalDiscount,
            student.TotalPayable,
            paid,
            due,
            invoicePayments
        );
    }
}