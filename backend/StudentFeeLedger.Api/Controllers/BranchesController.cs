// Controllers/BranchesController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/branches")]
public class BranchesController : ControllerBase
{
    private readonly AppDbContext _db;
    public BranchesController(AppDbContext db) { _db = db; }

    [HttpGet]
    public async Task<IActionResult> GetAll()
        => Ok(await _db.Set<Branch>().OrderBy(b => b.Code).ToListAsync());

    // POST /api/branches { name: "Mirpur", code: "001", address: "Mirpur-10" }
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBranchRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Code))
            return UnprocessableEntity(new { error = "Name and Code are required" });

        if (await _db.Set<Branch>().AnyAsync(b => b.Code == req.Code))
            return UnprocessableEntity(new { error = $"Branch code {req.Code} already exists" });

        var branch = new Branch { Name = req.Name, Code = req.Code, Address = req.Address ?? "" };
        _db.Set<Branch>().Add(branch);
        await _db.SaveChangesAsync();
        return Created($"/api/branches/{branch.Id}", branch);
    }

    public record CreateBranchRequest(string Name, string Code, string? Address);
}