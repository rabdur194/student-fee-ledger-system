// Services/EnrollmentDtos.cs
// DTO = Data Transfer Object. What frontend sends, and what we return.
// We NEVER send the Entity directly. Why? Entity has Id, internal fields.
// DTO is clean, only what cashier needs.

namespace StudentFeeLedger.Api.Services;

// What frontend sends to enroll a student
public record EnrollStudentRequest(
    string StudentName,      // "Rahim"
    string Mobile,           // "01712345678"
    int BranchId,            // 1 = Mirpur
    int ProgramId,           // 1 = HSC
    decimal DiscountPercent, // 10.00 = 10% discount. Max 2 decimals.
    List<int> CourseIds      // [1, 2] = Physics, Chemistry
);

// What we return after enrollment
public record EnrollStudentResponse(
    int StudentId,
    string StudentName,
    long TotalFee,
    long TotalDiscount,
    long TotalPayable,
    List<string> CourseNames
);