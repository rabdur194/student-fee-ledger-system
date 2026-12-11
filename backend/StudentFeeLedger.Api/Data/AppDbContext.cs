// Data/AppDbContext.cs
// The Manager that talks to Postgres.
// DbSet<T> = "This Entity is a table, please manage it."

using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Data;

public class AppDbContext : DbContext
{
    // Constructor: ASP.NET gives us the connection string from appsettings.json
    // We just pass it to DbContext.
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // Each DbSet = One table in Postgres
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<StudyProgram> StudyPrograms => Set<StudyProgram>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<EnrollmentCourse> EnrollmentCourses => Set<EnrollmentCourse>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Reversal> Reversals => Set<Reversal>();
    public DbSet<ReceiptCounter> ReceiptCounters => Set<ReceiptCounter>();

    // OnModelCreating = "When you create tables, use THESE rules"
    // This is where we set unique rules, indexes, table names.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- Branch ---
        // Branch Code must be unique: you can't have two "003" branches.
        // Index = makes lookups fast. Like an index in a book.
        modelBuilder.Entity<Branch>()
            .HasIndex(b => b.Code)
            .IsUnique();

        // --- StudyProgram ---
        modelBuilder.Entity<StudyProgram>()
            .HasIndex(p => p.Name)
            .IsUnique();

        // --- Course ---
        // One program cannot have two courses with same name.
        // e.g. HSC cannot have two "Physics".
        modelBuilder.Entity<Course>()
            .HasIndex(c => new { c.ProgramId, c.Name })
            .IsUnique();

        // --- Student ---
        // Same mobile + same branch + same program = same student.
        // Prevents duplicate enrollment. We ALSO check this in Service code
        // (because DB error message is ugly, Service error is clean 422).
        modelBuilder.Entity<Student>()
            .HasIndex(s => new { s.Mobile, s.BranchId, s.ProgramId })
            .IsUnique();

        // --- Payment ---
        // Receipt number must be unique per branch.
        // e.g. Branch 003 cannot have two "003-000001".
        modelBuilder.Entity<Payment>()
            .HasIndex(p => new { p.BranchId, p.ReceiptNumber })
            .IsUnique();

        // IdempotencyKey must be unique. Same key = same payment.
        // This is the DB-level backup for our Service-level check.
        // If two requests race, DB blocks the second one.
        modelBuilder.Entity<Payment>()
            .HasIndex(p => p.IdempotencyKey)
            .IsUnique();

        // --- Reversal ---
        // One payment can have only ONE reversal. You can't reverse twice.
        modelBuilder.Entity<Reversal>()
            .HasIndex(r => r.PaymentId)
            .IsUnique();

        // --- ReceiptCounter ---
        // One counter row per branch. Only one.
        modelBuilder.Entity<ReceiptCounter>()
            .HasIndex(r => r.BranchId)
            .IsUnique();
    }
}