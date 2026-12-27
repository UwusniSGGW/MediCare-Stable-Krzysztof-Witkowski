using MedirCareApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Configure database connection (will be provided via environment variable)
string connectionString = Environment.GetEnvironmentVariable("DATABASE_URL") 
    ?? "";

var app = builder.Build();

// Map API endpoints using ASP.NET Core built-in Controllers
app.MapControllers();

// Health check endpoint
app.MapGet("/health", () => "OK");

app.Run();
