// Controllers/ReportsController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api")]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ReportsController(AppDbContext db) { _db = db; }

    // GET /api/branches/1/collections?date=2026-12-12
    // PDF rule (Decision #12): Collection = Payments RECEIVED that Dhaka day - Reversals CREATED that Dhaka day
    [HttpGet("branches/{branchId}/collections")]
    public async Task<IActionResult> Collection(int branchId, [FromQuery] string date)
    {
        if (!DateOnly.TryParse(date, out var day))
            return BadRequest(new { error = "date must be YYYY-MM-DD" });

        // Dhaka midnight = previous day 18:00 UTC (UTC+6)
        var startUtc = new DateTime(day.Year, day.Month, day.Day, 0, 0, 0, DateTimeKind.Utc).AddHours(-6);
        var endUtc = startUtc.AddDays(1);

        var payments = await _db.Set<Payment>()
            .Where(p => p.BranchId == branchId && p.ReceivedAtUtc >= startUtc && p.ReceivedAtUtc < endUtc)
            .ToListAsync();

        // Reversal has no BranchId — get branch via its Payment
        var branchPaymentIds = await _db.Set<Payment>()
            .Where(p => p.BranchId == branchId)
            .Select(p => p.Id)
            .ToListAsync();

        var reversals = await _db.Set<Reversal>()
            .Where(r => branchPaymentIds.Contains(r.PaymentId)
                && r.CreatedAtUtc >= startUtc && r.CreatedAtUtc < endUtc)
            .ToListAsync();

        var totalPayments = payments.Sum(p => p.Amount);
        var totalReversed = 0L;
        foreach (var r in reversals)
        {
            var orig = payments.FirstOrDefault(p => p.Id == r.PaymentId)
                ?? await _db.Set<Payment>().FindAsync(r.PaymentId);
            if (orig != null) totalReversed += orig.Amount;
        }

        return Ok(new
        {
            branchId,
            date,
            totalPayments,
            totalReversed,
            netCollection = totalPayments - totalReversed,
            paymentCount = payments.Count,
            reversalCount = reversals.Count,
            payments = payments.Select(p => new { p.Id, p.StudentId, p.ReceiptNumber, p.Amount, p.ReceivedAtUtc, p.IsReversed }),
            reversals = reversals.Select(r => new { r.Id, r.PaymentId, r.Reason, r.CreatedAtUtc })
        });
    }

    // GET /api/reports/invoice/{studentId}
    // PDF ALLOWED HELPER - reuses Students GetById shape, so Invoice has its own endpoint
    [HttpGet("reports/invoice/{studentId}")]
    public async Task<IActionResult> GetInvoice(int studentId)
    {
        var student = await _db.Set<Student>().FindAsync(studentId);
        if (student == null) return NotFound();

        var enrollments = await _db.Set<EnrollmentCourse>()
            .Where(e => e.StudentId == studentId)
            .ToListAsync();

        var payments = await _db.Set<Payment>()
            .Where(p => p.StudentId == studentId)
            .OrderByDescending(p => p.ReceivedAtUtc)
            .ToListAsync();

        var reversals = await _db.Set<Reversal>()
            .Where(r => payments.Select(p => p.Id).Contains(r.PaymentId))
            .ToListAsync();

        var paid = payments.Where(p => !p.IsReversed).Sum(p => p.Amount);
        var program = await _db.Set<StudyProgram>().FindAsync(student.ProgramId);

        return Ok(new
        {
            student.Id,
            StudentName = student.Name,
            student.Mobile,
            student.BranchId,
            programName = program?.Name ?? "-",
            student.DiscountPercent,
            student.TotalPayable,
            Paid = paid,
            Due = student.TotalPayable - paid,
            Courses = enrollments.Select(e => new { e.CourseId, e.CourseName, e.SnapshotFee }),
            Payments = payments.Select(p => new
            {
                p.Id,
                ReceiptNumber = p.ReceiptNumber,
                p.Amount,
                ReceivedAtUtc = p.ReceivedAtUtc,
                p.IsReversed,
                ReversalReason = reversals.FirstOrDefault(r => r.PaymentId == p.Id)?.Reason
            })
        });
    }

    // GET /api/reports/due?branchId=1
    // Due = TotalPayable - Paid (excluding reversed), only Due > 0, sorted Due desc
    [HttpGet("reports/due")]
    public async Task<IActionResult> Due([FromQuery] int? branchId)
    {
        var students = _db.Set<Student>().AsQueryable();
        if (branchId.HasValue) students = students.Where(s => s.BranchId == branchId.Value);

        var list = await students.OrderBy(s => s.Name).ToListAsync();
        var programs = await _db.Set<StudyProgram>().ToDictionaryAsync(p => p.Id, p => p.Name);

        var result = new List<object>();

        foreach (var s in list)
        {
            var paid = await _db.Set<Payment>()
                .Where(p => p.StudentId == s.Id && !p.IsReversed)
                .SumAsync(p => (long?)p.Amount) ?? 0;

            var due = s.TotalPayable - paid;
            if (due <= 0) continue; // skip fully paid

            var courses = await _db.Set<EnrollmentCourse>()
                .Where(e => e.StudentId == s.Id)
                .Select(e => e.CourseName)
                .ToListAsync();

            result.Add(new
            {
                s.Id,
                StudentName = s.Name,
                s.Mobile,
                s.BranchId,
                s.ProgramId,
                programName = programs.TryGetValue(s.ProgramId, out var pn) ? pn : "-",
                courses,
                TotalPayable = s.TotalPayable,
                Paid = paid,
                Due = due
            });
        }

        // Due desc, not Name
        result = result.OrderByDescending(x => (long)x.GetType().GetProperty("Due")!.GetValue(x)!).ToList();

        return Ok(result);
    }
}