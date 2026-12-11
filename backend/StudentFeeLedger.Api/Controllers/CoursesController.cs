// Controllers/CoursesController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController : ControllerBase
{
    private readonly AppDbContext _db;
    public CoursesController(AppDbContext db) { _db = db; }

    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await _db.Set<Course>().OrderBy(c => c.Name).ToListAsync());

    // PATCH /api/courses/1 { fee: 3600 }
    // PDF rule: changing fee does NOT change old students (SnapshotFee protects them)
    [HttpPatch("{id}")]
    public async Task<IActionResult> UpdateFee(int id, [FromBody] UpdateFeeRequest req)
    {
        if (req.Fee <= 0)
            return UnprocessableEntity(new { error = "Fee must be > 0" });

        var course = await _db.Set<Course>().FindAsync(id);
        if (course == null) return NotFound(new { error = "Course not found" });

        course.CurrentFee = req.Fee;
        await _db.SaveChangesAsync();
        return Ok(course);
    }

    public record UpdateFeeRequest(long Fee);
}