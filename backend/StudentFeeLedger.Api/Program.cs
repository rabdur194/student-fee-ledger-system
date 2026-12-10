// Program.cs - entry point. Kept tiny on purpose.
// All rules live in Domain/ and Services/, not here.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
app.MapGet("/", () => "Student Fee Ledger API is running");
app.Run("http://*:8080");