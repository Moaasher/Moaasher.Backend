using EGX.Vision.Application;
using EGX.Vision.Infrastructure;
using EGX.Vision.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

var connectionString =
    Environment.GetEnvironmentVariable("MOASHER_CONNECTION")
    ?? throw new InvalidOperationException(
        "MOASHER_CONNECTION environment variable is not set.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddPersistence(connectionString);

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