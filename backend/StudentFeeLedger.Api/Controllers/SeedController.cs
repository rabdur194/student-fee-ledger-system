// Controllers/SeedController.cs
// DEV ONLY: Creates demo data so you can test.
// In production, you would have an Admin UI for this.

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/seed")]
public class SeedController : ControllerBase
{
    private readonly AppDbContext _db;

    public SeedController(AppDbContext db)
    {
        _db = db;
    }

    // POST /api/seed
    [HttpPost]
    public async Task<IActionResult> Seed()
    {
        if (await _db.Branches.AnyAsync())
            return Ok(new { message = "Already seeded." });

        var mirpur = new Branch { Name = "Mirpur", Code = "001", Address = "Mirpur, Dhaka" };
        var uttara = new Branch { Name = "Uttara", Code = "002", Address = "Uttara, Dhaka" };
        _db.Branches.AddRange(mirpur, uttara);
        await _db.SaveChangesAsync();

        var hsc = new StudyProgram { Name = "HSC" };
        var ssc = new StudyProgram { Name = "SSC" };
        _db.StudyPrograms.AddRange(hsc, ssc);
        await _db.SaveChangesAsync();

        _db.Courses.AddRange(
            new Course { ProgramId = hsc.Id, Name = "Physics", CurrentFee = 3560 },
            new Course { ProgramId = hsc.Id, Name = "Chemistry", CurrentFee = 3400 },
            new Course { ProgramId = hsc.Id, Name = "Math", CurrentFee = 3000 },
            new Course { ProgramId = ssc.Id, Name = "General Math", CurrentFee = 2500 }
        );
        await _db.SaveChangesAsync();

        return Ok(new { message = "Seeded: 2 branches, 2 programs, 4 courses." });
    }
}