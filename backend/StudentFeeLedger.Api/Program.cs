// Program.cs - entry point
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Services; // <-- ADD THIS

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<EnrollmentService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<ReversalService>();
builder.Services.AddScoped<ReportService>(); 

var app = builder.Build();
app.MapGet("/", () => "Student Fee Ledger API is running");
app.Run("http://*:8080");