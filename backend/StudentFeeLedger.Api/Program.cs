// Program.cs
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Services;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// 1. DB: Render env first, appsettings fallback for local Docker / dotnet run
// On Render set: ConnectionStrings__DefaultConnection = Host=...;Port=5432;Database=...;Username=...;Password=...
var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<EnrollmentService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<ReversalService>();
builder.Services.AddScoped<ReportService>();

// Enable Controllers
builder.Services.AddControllers();

// 2. CORS: Vercel domain via env, localhost fallback
// Local: no env -> http://localhost:5173 works
// Render env: ALLOWED_ORIGINS = https://your-app.vercel.app,http://localhost:5173
var allowedOrigins = Environment.GetEnvironmentVariable("ALLOWED_ORIGINS")
    ?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
    ?? new[] { "http://localhost:5173" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader(); // allows Idempotency-Key
    });
});

// --- REDIS: MUST BE BEFORE Build() ---
// Local: appsettings "Redis": "localhost:6379"
// Docker: docker-compose override "redis:6379"
// Render: env Redis = <render-redis-host>:6379
var redisConnection = Environment.GetEnvironmentVariable("Redis")
    ?? builder.Configuration.GetValue<string>("Redis")
    ?? "localhost:6379";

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
// ONLY ONCE.
builder.Services.AddSingleton(new RedisCacheService(redis));
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://*:{port}");
// ---- ONLY NOW Build ----
var app = builder.Build();

// UseCors ONCE, with policy name, before MapControllers
app.UseCors("AllowFrontend");

// Auto-apply migrations on startup.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

app.MapControllers();
app.MapGet("/", () => "Student Fee Ledger API is running");

// 3. PORT: Don't hard-code 8080. Render gives PORT env (usually 10000).
// Local: no PORT -> fallback 8080, so PDF localhost:8080 still works.


// NOTHING goes after app.Run() - code here never runs.