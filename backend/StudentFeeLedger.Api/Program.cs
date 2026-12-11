// Program.cs
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<EnrollmentService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<ReversalService>();
builder.Services.AddScoped<ReportService>();

// NEW: Enable Controllers
builder.Services.AddControllers();

// NEW: Allow frontend (React on localhost:5173) to call API
// Without this, browser blocks frontend -> API calls (CORS error)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();
// Auto-apply migrations on startup.
// In dev, this creates tables if they don't exist.
// In production, I would run migrations in CI/CD, not on startup - but for this assessment, startup is fine to understand the flow.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}
app.UseCors(); // Must be before MapControllers
app.MapControllers(); // <-- NEW: Map all Controllers
app.MapGet("/", () => "Student Fee Ledger API is running");
app.Run("http://*:8080");