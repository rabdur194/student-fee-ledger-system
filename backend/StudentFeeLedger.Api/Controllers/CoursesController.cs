using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CoursesController : ControllerBase
{
    private readonly AppDbContext _db;
    public CoursesController(AppDbContext db) { _db = db; }

    // GET /api/courses?programId=1
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int programId)
    {
        var list = await _db.Set<Course>()
            .Where(c => c.ProgramId == programId)
            .OrderBy(c => c.Id)
            .ToListAsync();
        return Ok(list);
    }
}