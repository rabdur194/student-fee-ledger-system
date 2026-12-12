// Controllers/StudentsController.cs
// Door for enrollment.
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;
using StudentFeeLedger.Api.Services;

// Controllers/StudentsController.cs
// Door for enrollment.

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly EnrollmentService _enrollment;
    private readonly AppDbContext _db;

    public StudentsController(EnrollmentService enrollment, AppDbContext db)
    {
        _enrollment = enrollment;
        _db = db;
    }

    // POST /api/students
    [HttpPost]
    public async Task<IActionResult> Enroll([FromBody] EnrollStudentRequest request)
    {
        try
        {
            var result = await _enrollment.EnrollAsync(request);
            return Created($"/api/students/{result.StudentId}", result);
        }
        catch (InvalidOperationException ex)
        {
            return UnprocessableEntity(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return UnprocessableEntity(new { error = ex.Message });
        }
    }

    // GET /api/students?branchId=1&search=Rahim
    // PDF #7: List + search by name/mobile, with payable / paid / due + program + courses
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? branchId, [FromQuery] string? search)
    {
        var query = _db.Set<Student>().AsQueryable();

        if (branchId.HasValue)
            query = query.Where(s => s.BranchId == branchId.Value);

      if (!string.IsNullOrWhiteSpace(search))
{
    var pattern = $"%{search.Trim()}%";
    // ILIKE = case-insensitive LIKE in Postgres
    // "ABDUR", "abdur", "Abdur" all match "Abdur Rahman"
    query = query.Where(s =>
        EF.Functions.ILike(s.Name, pattern) ||
        EF.Functions.ILike(s.Mobile, pattern));
}
        var students = await query.OrderByDescending(s => s.Id).ToListAsync();

        // Load all programs once, not 1 query per student
        var programs = await _db.Set<StudyProgram>().ToDictionaryAsync(p => p.Id, p => p.Name);

        var result = new List<object>();
        foreach (var s in students)
        {
            var payments = await _db.Set<Payment>()
                .Where(p => p.StudentId == s.Id && !p.IsReversed)
                .ToListAsync();

            var paid = payments.Sum(p => p.Amount);
            var due = s.TotalPayable - paid;

            // Courses from snapshot — CourseName never changes even if Course is renamed/deleted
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
                s.TotalPayable,
                Paid = paid,
                Due = due
            });
        }
        return Ok(result);
    }

    // GET /api/students/2
    // PDF #8: Details - course-wise fee, discount, payable, paid, due, payments/reversals
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var student = await _db.Set<Student>().FindAsync(id);
        if (student == null) return NotFound();

        var enrollments = await _db.Set<EnrollmentCourse>()
            .Where(e => e.StudentId == id)
            .ToListAsync();

        var payments = await _db.Set<Payment>()
            .Where(p => p.StudentId == id)
            .OrderByDescending(p => p.ReceivedAtUtc)
            .ToListAsync();

        var reversals = await _db.Set<Reversal>()
            .Where(r => payments.Select(p => p.Id).Contains(r.PaymentId))
            .ToListAsync();

        var paid = payments.Where(p => !p.IsReversed).Sum(p => p.Amount);
        var due = student.TotalPayable - paid;

        var program = await _db.Set<StudyProgram>().FindAsync(student.ProgramId);

        return Ok(new
        {
            student.Id,
            StudentName = student.Name,
            student.Mobile,
            student.BranchId,
            student.ProgramId,
            programName = program?.Name ?? "-",
            student.DiscountPercent,
            student.TotalPayable,
            Paid = paid,
            Due = due,
            Courses = enrollments.Select(e => new
            {
                e.CourseId,
                e.CourseName,
                e.SnapshotFee
            }),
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
    // GET /api/students/{id}/payments
// PDF ALLOWED HELPER - same data as GetById.Payments, just payments-only for Invoice page
[HttpGet("{id}/payments")]
public async Task<IActionResult> GetPayments(int id)
{
    var student = await _db.Set<Student>().FindAsync(id);
    if (student == null) return NotFound();

    var payments = await _db.Set<Payment>()
        .Where(p => p.StudentId == id)
        .OrderByDescending(p => p.ReceivedAtUtc)
        .ToListAsync();

    var reversals = await _db.Set<Reversal>()
        .Where(r => payments.Select(p => p.Id).Contains(r.PaymentId))
        .ToListAsync();

    return Ok(payments.Select(p => new
    {
        p.Id,
        ReceiptNumber = p.ReceiptNumber,
        p.Amount,
        ReceivedAtUtc = p.ReceivedAtUtc,
        p.IsReversed,
        ReversalReason = reversals.FirstOrDefault(r => r.PaymentId == p.Id)?.Reason
    }));
}
}