// Controllers/StudentsController.cs
// Door for enrollment.

using Microsoft.AspNetCore.Mvc;
using StudentFeeLedger.Api.Services;

namespace StudentFeeLedger.Api.Controllers;

// [ApiController] = "Do automatic validation for me. If JSON is wrong, return 400."
// [Route] = "All URLs in this file start with api/students"
[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly EnrollmentService _enrollment;

    // Dependency Injection: ASP.NET gives us EnrollmentService automatically
    public StudentsController(EnrollmentService enrollment)
    {
        _enrollment = enrollment;
    }

    // POST /api/students
    // Body: { StudentName, Mobile, BranchId, ProgramId, DiscountPercent, CourseIds }
    [HttpPost]
    public async Task<IActionResult> Enroll([FromBody] EnrollStudentRequest request)
    {
        try
        {
            var result = await _enrollment.EnrollAsync(request);
            // 201 Created = "Created successfully". 200 is OK, 201 is "Created a new thing".
            // We return the created student data.
            return Created($"/api/students/{result.StudentId}", result);
        }
        catch (InvalidOperationException ex)
        {
            // Business rule broken: e.g. "Already enrolled"
            // 422 = "I understand your request, but I refuse to do it because of business rule."
            // 400 would be "Your JSON is wrong". 422 is "Your JSON is right, but business says no."
            return UnprocessableEntity(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            // Validation failed: e.g. Discount > 100, Course not found
            return UnprocessableEntity(new { error = ex.Message });
        }
    }
}