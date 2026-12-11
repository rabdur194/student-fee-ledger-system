// Controllers/BranchesController.cs
// GET /api/branches -> List all branches for dropdowns.
// Read-only. No create/update here - branches are master data, seeded in DB.

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BranchesController : ControllerBase
{
    private readonly AppDbContext _db;

    public BranchesController(AppDbContext db)
    {
        _db = db;
    }

    // GET /api/branches
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var branches = await _db.Branches
            .OrderBy(b => b.Id)
            .ToListAsync();
        return Ok(branches);
    }
}