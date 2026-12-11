// Program.cs - entry point
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Read connection string from appsettings.json
// In Docker, Host will be "postgres" (container name), not localhost.
// We override it with env var in docker-compose later.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();
app.MapGet("/", () => "Student Fee Ledger API is running");
app.Run("http://*:8080");