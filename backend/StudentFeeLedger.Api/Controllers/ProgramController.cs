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

    public record CreateProgramRequest(string Name);
}