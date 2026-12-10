// Domain/Entities.cs
// These become tables in Postgres.
// Money is stored as 'long' in DB (simplest for EF Core).
// Money object is used in Services for calculations.

namespace StudentFeeLedger.Api.Domain;

// Branch = a coaching center location, e.g. Mirpur, Dhaka
public class Branch
{
    public int Id { get; set; }                    // Primary key, auto-increment: 1, 2, 3...
    public string Name { get; set; } = "";        // e.g. "Mirpur"
    public string Code { get; set; } = "";         // e.g. "003" - 3 digits, unique. Used in receipt: 003-000001
    public string? Address { get; set; }          // ? = can be empty
}

// StudyProgram = e.g. "HSC", "SSC", "Web Development"
public class StudyProgram
{
    public int Id { get; set; }
    public string Name { get; set; } = "";         // e.g. "HSC"
    // One program has MANY courses. EF Core will link them by ProgramId.
    public List<Course> Courses { get; set; } = new();
}

// Course = e.g. "Physics", fee 3560
public class Course
{
    public int Id { get; set; }
    public int ProgramId { get; set; }             // Which program does it belong to? Foreign key.
    public string Name { get; set; } = "";         // e.g. "Physics"
    public long CurrentFee { get; set; }           // Current fee in Taka. Changing this does NOT change old students.
}

// Student = enrolled student
public class Student
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Mobile { get; set; } = "";       // Must be unique per branch+program (we check in Service)
    public int BranchId { get; set; }              // Which branch enrolled them?
    public int ProgramId { get; set; }             // Which program?
    public decimal DiscountPercent { get; set; }   // e.g. 5.50 - max 2 decimals, 0-100
    public long TotalFee { get; set; }             // Sum of snapshot fees at enrollment
    public long TotalDiscount { get; set; }        // TotalFee * DiscountPercent / 100, rounded
    public long TotalPayable { get; set; }         // TotalFee - TotalDiscount. This NEVER changes after enrollment.

    // Navigation: EF Core fills these when we ask with .Include()
    public List<EnrollmentCourse> EnrollmentCourses { get; set; } = new();
    public List<Payment> Payments { get; set; } = new();
}

// EnrollmentCourse = "Student X enrolled in Course Y, at fee Z at that time"
// This is the SNAPSHOT. The most important table for the spec.
public class EnrollmentCourse
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int CourseId { get; set; }
    public long SnapshotFee { get; set; }          // Fee AT enrollment time. Never changes, even if Course.CurrentFee changes later.
    public string CourseName { get; set; } = "";   // Snapshot name too, in case course is renamed.
}

// Payment = one "Take Money" action
public class Payment
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int BranchId { get; set; }
    public long Amount { get; set; }               // In Taka, must be > 0 and <= Due
    public string ReceiptNumber { get; set; } = ""; // e.g. "003-000001" - unique per branch, no gap, never reused
    public DateTime ReceivedAtUtc { get; set; }    // ALWAYS UTC in DB. Convert to Dhaka only for display.
    public bool IsReversed { get; set; }           // false = valid, true = reversed. We NEVER delete payments.
    public string IdempotencyKey { get; set; } = ""; // The uuid from frontend. Prevents double-click duplicate.
}

// Reversal = "Undo this payment"
public class Reversal
{
    public int Id { get; set; }
    public int PaymentId { get; set; }             // Which payment was reversed? One reversal per payment.
    public string Reason { get; set; } = "";       // Cashier must write why. Required.
    public DateTime CreatedAtUtc { get; set; }     // When was it reversed? This day counts for collection report.
}

// ReceiptCounter = "What is the next receipt number for this branch?"
// One row per branch. Locked with FOR UPDATE during payment.
public class ReceiptCounter
{
    public int Id { get; set; }
    public int BranchId { get; set; }
    public long LastSequence { get; set; }         // Last used number. Next = LastSequence + 1. e.g. 5 -> next is 6 -> "003-000006"
}