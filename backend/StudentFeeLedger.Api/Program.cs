// Program.cs
using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Services;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

// 1. DB: Render env first, appsettings fallback for local Docker / dotnet run
// On Render set: ConnectionStrings__DefaultConnection = Host=...;Port=5432;Database=...;Username=...;Password=...
var rawConnection = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "";

// Accept BOTH Host=... AND postgresql://... (Render gives postgresql://)
string connectionString = rawConnection.Trim().Trim('"').Trim('\'');
if (connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
    connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
{
    var uri = new Uri(connectionString);
    var userInfo = uri.UserInfo.Split(':', 2);
    var user = Uri.UnescapeDataString(userInfo[0]);
    var pass = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";
    var dbName = uri.AbsolutePath.Trim('/');
    var portPart = uri.Port > 0 ? uri.Port : 5432;
    connectionString = $"Host={uri.Host};Port={portPart};Database={dbName};Username={user};Password={pass};SSL Mode=Require;Trust Server Certificate=true";
}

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
// Render: env Redis = redis://red-xxxx:6379
var redisRaw = Environment.GetEnvironmentVariable("Redis")
    ?? builder.Configuration.GetValue<string>("Redis")
    ?? "localhost:6379";

// StackExchange.Redis wants host:port, not redis://host:port
// So strip redis:// if present
string redisConnection = redisRaw.Trim();
if (redisConnection.StartsWith("redis://", StringComparison.OrdinalIgnoreCase))
{
    var redisUri = new Uri(redisConnection);
    redisConnection = redisUri.Port > 0
        ? $"{redisUri.Host}:{redisUri.Port}"
        : redisUri.Host;
    // If Render ever adds password: redis://default:pass@host:6379
    if (!string.IsNullOrEmpty(redisUri.UserInfo))
    {
        var parts = redisUri.UserInfo.Split(':', 2);
        var redisPass = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : "";
        if (!string.IsNullOrEmpty(redisPass))
            redisConnection += $",password={redisPass}";
    }
}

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

// 3. PORT: Don't hard-code 8080. Render gives PORT env (usually 10000).
// Local: no PORT -> fallback 8080, so PDF localhost:8080 still works.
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

// THIS WAS MISSING — without this, app exits with code 0 after Migrate()
app.Run();