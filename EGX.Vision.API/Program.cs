
using Application;
using Application.Common.Interfaces;
using EGX.Vision.Persistence;
using EGX.Vision.Persistence.Repositories;
using Infrastructure.MarketData.Importers;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var connectionString =
    Environment.GetEnvironmentVariable("MOASHER_CONNECTION")
    ?? throw new InvalidOperationException(
        "MOASHER_CONNECTION environment variable is not set.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options
        .UseNpgsql(connectionString)
        .UseSnakeCaseNamingConvention());

// Application services
builder.Services.AddApplication();

// CSV Importer
builder.Services.AddScoped<IPriceImporter, CsvPriceImporter>();

// Database Repository
builder.Services.AddScoped<
    IDailyPriceImportRepository,
    EfDailyPriceImportRepository>();

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();


