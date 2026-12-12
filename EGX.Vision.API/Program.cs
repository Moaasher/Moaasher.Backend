using System.IO;
using EGX.Vision.API.Extensions;
using EGX.Vision.API.Middleware;
using EGX.Vision.Application;
using EGX.Vision.Infrastructure;
using EGX.Vision.Persistence;
using EGX.Vision.Persistence.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    var keyDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "EGX.Vision",
        "DataProtection-Keys");
    var dataProtection = builder.Services.AddDataProtection()
        .SetApplicationName("EGX.Vision")
        .PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
    if (OperatingSystem.IsWindows())
    {
        dataProtection.ProtectKeysWithDpapi();
    }
}

builder.Services.AddControllers();

var connectionString =
    Environment.GetEnvironmentVariable("MOASHER_CONNECTION")
    ?? throw new InvalidOperationException(
        "MOASHER_CONNECTION environment variable is not set.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration,
    builder.Environment.IsDevelopment());
builder.Services.AddPersistence(
    connectionString);
builder.Services.Configure<BootstrapAdminOptions>(
    builder.Configuration.GetSection(BootstrapAdminOptions.SectionName));
builder.Services.AddJwtAuthentication();
builder.Services
    .AddAuthorizationBuilder()
    .SetFallbackPolicy(
        new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build());
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddAuthRateLimiting();

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
