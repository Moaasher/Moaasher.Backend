using System.IO;
using EGX.Vision.API.Extensions;
using EGX.Vision.API.Middleware;
using EGX.Vision.Application;
using EGX.Vision.Infrastructure;
using EGX.Vision.Persistence;
using EGX.Vision.Persistence.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets<Program>(optional: true);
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
else
{
    var keyPath = builder.Configuration["DataProtection:KeysPath"];
    var certificatePath = builder.Configuration["DataProtection:CertificatePath"];
    var certificatePassword = builder.Configuration["DataProtection:CertificatePassword"];
    if (string.IsNullOrWhiteSpace(keyPath) || string.IsNullOrWhiteSpace(certificatePath) || string.IsNullOrWhiteSpace(certificatePassword))
        throw new InvalidOperationException("DataProtection:KeysPath, CertificatePath, and CertificatePassword are required outside Development.");
    if (!File.Exists(certificatePath)) throw new InvalidOperationException("Configured Data Protection certificate file does not exist.");
    var certificate = System.Security.Cryptography.X509Certificates.X509CertificateLoader.LoadPkcs12FromFile(certificatePath, certificatePassword);
    builder.Services.AddDataProtection()
        .SetApplicationName("EGX.Vision")
        .PersistKeysToFileSystem(new DirectoryInfo(keyPath))
        .ProtectKeysWithCertificate(certificate);
}

builder.Services.AddControllers();
builder.Services.AddTrustedForwardedHeaders(builder.Configuration);
if (!builder.Environment.IsDevelopment())
{
    var allowedHosts = builder.Configuration["AllowedHosts"];
    if (string.IsNullOrWhiteSpace(allowedHosts) || allowedHosts == "*")
        throw new InvalidOperationException("AllowedHosts must contain the deployment host outside Development.");
}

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
builder.Services.AddSwaggerDocumentation();

var app = builder.Build();

app.UseSwaggerDocumentation();
app.UseForwardedHeaders();
app.UseHttpsRedirection();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseMiddleware<GlobalExceptionMiddleware>();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
