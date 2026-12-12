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
            // POST /api/courses { programId: 5, name: "React", fee: 5000 }
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCourseRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return UnprocessableEntity(new { error = "Course name is required" });
        if (req.Fee <= 0)
            return UnprocessableEntity(new { error = "Fee must be > 0" });

        var program = await _db.Set<StudyProgram>().FindAsync(req.ProgramId);
        if (program == null) return NotFound(new { error = "Program not found" });

        if (await _db.Set<Course>().AnyAsync(c => c.ProgramId == req.ProgramId && c.Name == req.Name))
            return UnprocessableEntity(new { error = $"Course {req.Name} already exists in this program" });

        var course = new Course { ProgramId = req.ProgramId, Name = req.Name, CurrentFee = req.Fee };
        _db.Set<Course>().Add(course);
        await _db.SaveChangesAsync();
        return Created($"/api/courses/{course.Id}", course);
    }

    public record CreateCourseRequest(int ProgramId, string Name, long Fee);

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
    // DELETE /api/courses/5 — only if never enrolled
[HttpDelete("{id}")]
public async Task<IActionResult> Delete(int id)
{
    var course = await _db.Set<Course>().FindAsync(id);
    if (course == null) return NotFound(new { error = "Course not found" });

    // If your join table is named EnrollmentCourse, check it here
    var used = await _db.Set<EnrollmentCourse>().AnyAsync(ec => ec.CourseId == id);
    if (used)
        return UnprocessableEntity(new { error = "Cannot delete - students are enrolled in this course" });

    _db.Set<Course>().Remove(course);
    await _db.SaveChangesAsync();
    return Ok(new { message = "Course deleted" });
}

    public record UpdateFeeRequest(long Fee);
}