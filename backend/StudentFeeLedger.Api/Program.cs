// Program.cs


using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Services;
using StackExchange.Redis;


var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddScoped<EnrollmentService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<ReversalService>();
builder.Services.AddScoped<ReportService>();



// Enable Controllers
builder.Services.AddControllers();


// Allow frontend (React on localhost:5173) to call API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
              .AllowAnyMethod()
              .AllowAnyHeader(); // <-- this is the fix, allows Idempotency-Key
    });
});


// --- REDIS: MUST BE BEFORE Build() ---
// In Docker, Host = "redis" service name.
// In appsettings.json, "Redis": "localhost:6379" for local dev.
// In docker-compose, override with "redis:6379".
var redisConnection = builder.Configuration.GetValue<string>("Redis") ?? "localhost:6379";

IConnectionMultiplexer? redis = null;
try
{
    redis = ConnectionMultiplexer.Connect(redisConnection);
}
catch
{
    // Redis down at startup -> redis stays null.
    // RedisCacheService handles null = API works without cache.
    redis = null;
}

// Register RedisCacheService directly with the (maybe null) redis.
// ONLY ONCE. Delete the other AddSingleton<RedisCacheService>() line.
builder.Services.AddSingleton(new RedisCacheService(redis));

// ---- ONLY NOW Build ----
var app = builder.Build();

app.UseCors("AllowFrontend");
// Auto-apply migrations on startup.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}


app.UseCors(); // Must be before MapControllers
app.MapControllers();
app.MapGet("/", () => "Student Fee Ledger API is running");
app.Run("http://*:8080");

// NOTHING goes after app.Run() - code here never runs.