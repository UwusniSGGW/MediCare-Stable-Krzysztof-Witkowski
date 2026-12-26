using MedirCareApi.Models;

var builder = WebApplication.CreateBuilder(args);

// Configure database connection (will be provided via environment variable)
string connectionString = Environment.GetEnvironmentVariable("DATABASE_URL") 
    ?? "postgresql://szpital_user:medicare123@db:5432/szpital_db";

var app = builder.Build();

// Map API endpoints using ASP.NET Core built-in Controllers
app.MapControllers();

// Health check endpoint
app.MapGet("/health", () => "OK");

app.Run();
