using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProgramsController : ControllerBase
{
    private readonly AppDbContext _db;
    public ProgramsController(AppDbContext db) { _db = db; }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var list = await _db.Set<StudyProgram>().OrderBy(p => p.Id).ToListAsync();
        return Ok(list);
    }
}