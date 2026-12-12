using EGX.Vision.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;

namespace EGX.Vision.Infrastructure.Tests.Identity;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SecurityApiCollection
{
    public const string Name = "Security API integration tests";
}

public sealed class SecurityApiFactory : WebApplicationFactory<Program>
{
    public const string BootstrapEmail = "test-bootstrap-admin@example.invalid";
    public const string BootstrapPassword = "Integration-Admin123!";
    private readonly string _connectionString;

    public SecurityApiFactory()
    {
        _connectionString = Environment.GetEnvironmentVariable("EGX_TEST_POSTGRES_CONNECTION")
            ?? throw new InvalidOperationException("Set EGX_TEST_POSTGRES_CONNECTION to a disposable PostgreSQL test database.");
        if (!_connectionString.Contains("test", StringComparison.OrdinalIgnoreCase)
            && !_connectionString.Contains("security", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Integration tests require a connection string whose database is clearly disposable (name contains test or security).");

        Environment.SetEnvironmentVariable("MOASHER_CONNECTION", _connectionString);
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_connectionString)
            .UseSnakeCaseNamingConvention()
            .Options;
        using var context = new AppDbContext(options);
        context.Database.Migrate();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.ConfigureTestServices(services =>
            services.AddSingleton<IStartupFilter, UniqueTestClientIpStartupFilter>());
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "EGX.Vision.IntegrationTests",
                ["Jwt:Audience"] = "EGX.Vision.IntegrationTests.Client",
                ["Jwt:SigningKey"] = "integration-test-signing-key-at-least-32-characters",
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenIdleDays"] = "7",
                ["Jwt:RefreshTokenAbsoluteDays"] = "30",
                ["BootstrapAdmin:Email"] = BootstrapEmail,
                ["BootstrapAdmin:Password"] = BootstrapPassword,
                ["BootstrapAdmin:FullName"] = "Integration Admin",
                ["AuthLinks:ClientBaseUrl"] = "http://localhost:3000"
            }));
    }
}

internal sealed class UniqueTestClientIpStartupFilter : IStartupFilter
{
    private static long _nextIp;

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, nextMiddleware) =>
        {
            var id = Interlocked.Increment(ref _nextIp);
            context.Connection.RemoteIpAddress = new System.Net.IPAddress(
                [0x20, 0x01, 0x0d, 0xb8, 0, 0, 0, 0, 0, 0, 0, 0, (byte)(id >> 24), (byte)(id >> 16), (byte)(id >> 8), (byte)id]);
            await nextMiddleware();
        });
        next(app);
    };
}
