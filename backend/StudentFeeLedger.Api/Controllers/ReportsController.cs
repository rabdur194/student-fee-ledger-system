// Controllers/ReportsController.cs

using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly ReportService _reports;

    public ReportsController(ReportService reports)
    {
        _reports = reports;
    }

    // GET /api/reports/collection?date=2026-12-10&branchId=1
    // date = Dhaka date, e.g. 2026-12-10
    [HttpGet("collection")]
    public async Task<IActionResult> Collection([FromQuery] string date, [FromQuery] int? branchId = null)
    {
        if (!DateOnly.TryParse(date, out var dhakaDate))
            return BadRequest(new { error = "date must be YYYY-MM-DD, e.g. 2026-12-10" });

        var result = await _reports.GetCollectionReportAsync(dhakaDate, branchId);
        return Ok(result);
    }

    // GET /api/reports/due?branchId=1&programId=1
    [HttpGet("due")]
    public async Task<IActionResult> Due([FromQuery] int? branchId = null, [FromQuery] int? programId = null)
    {
        var result = await _reports.GetDueReportAsync(branchId, programId);
        return Ok(result);
    }

    // GET /api/students/5/invoice
    // Note: Route is different - we use full route here
    [HttpGet("/api/students/{studentId}/invoice")]
    public async Task<IActionResult> Invoice(int studentId)
    {
        var result = await _reports.GetInvoiceAsync(studentId);
        if (result == null)
            return NotFound(new { error = "Student not found." });

        return Ok(result);
    }
}