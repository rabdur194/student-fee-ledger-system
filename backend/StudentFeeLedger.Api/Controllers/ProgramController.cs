// Controllers/ProgramsController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/programs")]
public class ProgramsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ProgramsController(AppDbContext db) { _db = db; }

    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await _db.Set<StudyProgram>().OrderBy(p => p.Name).ToListAsync());

    // POST /api/programs { name: "HSC" }
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProgramRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return UnprocessableEntity(new { error = "Name is required" });

        if (await _db.Set<StudyProgram>().AnyAsync(p => p.Name == req.Name))
            return UnprocessableEntity(new { error = $"Program {req.Name} already exists" });

        var program = new StudyProgram { Name = req.Name };
        _db.Set<StudyProgram>().Add(program);
        await _db.SaveChangesAsync();
        return Created($"/api/programs/{program.Id}", program);
    }
    // DELETE /api/programs/5 — only if no courses
[HttpDelete("{id}")]
public async Task<IActionResult> Delete(int id)
{
    var program = await _db.Set<StudyProgram>().FindAsync(id);
    if (program == null) return NotFound(new { error = "Program not found" });

    var hasCourses = await _db.Set<Course>().AnyAsync(c => c.ProgramId == id);
    if (hasCourses)
        return UnprocessableEntity(new { error = "Cannot delete - delete its courses first" });

    _db.Set<StudyProgram>().Remove(program);
    await _db.SaveChangesAsync();
    return Ok(new { message = "Program deleted" });
}

    public record CreateProgramRequest(string Name);
}