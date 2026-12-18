using System.Net;
using System.Text.Json;
using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Infrastructure;
using EGX.Vision.Infrastructure.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EGX.Vision.Infrastructure.Tests.Email;

public sealed class BrevoEmailSenderTests
{
    [Fact]
    public async Task SendAsync_PostsBrevoPayloadWithApiKey()
    {
        var handler = new CapturingHandler();
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.brevo.com/")
        };
        var sender = new BrevoEmailSender(
            client,
            Options.Create(new BrevoOptions
            {
                ApiKey = "test-api-key",
                SenderEmail = "sender@example.com",
                SenderName = "Test Sender"
            }));

        await sender.SendAsync(
            "recipient@example.com",
            "Test subject",
            "<p>Test body</p>",
            CancellationToken.None);

        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal(new Uri("https://api.brevo.com/v3/smtp/email"), handler.RequestUri);
        Assert.Equal("test-api-key", handler.ApiKey);
        using var payload = JsonDocument.Parse(handler.Body!);
        var root = payload.RootElement;
        Assert.Equal("sender@example.com", root.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("Test Sender", root.GetProperty("sender").GetProperty("name").GetString());
        Assert.Equal("recipient@example.com", root.GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Equal("Test subject", root.GetProperty("subject").GetString());
        Assert.Equal("<p>Test body</p>", root.GetProperty("htmlContent").GetString());
    }

    [Fact]
    public void AddInfrastructure_UsesLoggingSenderInDevelopmentWithoutApiKey()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience",
                ["Jwt:SigningKey"] = "integration-test-signing-key-at-least-32-characters",
                ["Jwt:AccessTokenMinutes"] = "15",
                ["Jwt:RefreshTokenIdleDays"] = "7",
                ["Jwt:RefreshTokenAbsoluteDays"] = "30",
                ["AuthLinks:ClientBaseUrl"] = "http://localhost:3000"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration, isDevelopment: true);

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IStartupValidator>().Validate();
        Assert.IsType<LoggingEmailSender>(provider.GetRequiredService<IEmailSender>());
    }

    [Fact]
    public void AddInfrastructure_UsesBrevoSenderInDevelopmentWhenApiKeyIsConfigured()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Brevo:ApiKey"] = "test-api-key",
                ["Brevo:SenderEmail"] = "sender@example.com",
                ["Brevo:SenderName"] = "Test Sender"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration, isDevelopment: true);

        using var provider = services.BuildServiceProvider();

        Assert.IsType<BrevoEmailSender>(provider.GetRequiredService<IEmailSender>());
    }

    [Fact]
    public void AddInfrastructure_RejectsMissingBrevoSettingsOutsideDevelopment()
    {
        var configuration = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInfrastructure(configuration, isDevelopment: false);
        using var provider = services.BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<BrevoOptions>>().Value);

        Assert.Contains("Brevo:ApiKey", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BrevoOptionsValidator_RejectsMissingSettings()
    {
        var result = new BrevoOptionsValidator().Validate(
            Options.DefaultName,
            new BrevoOptions { ApiKey = "test-api-key", SenderEmail = "sender@example.com" });

        Assert.True(result.Failed);
    }

    [Fact]
    public async Task LoggingEmailSender_DoesNotLogEmailBody()
    {
        var logger = new RecordingLogger<LoggingEmailSender>();
        var sender = new LoggingEmailSender(logger);

        await sender.SendAsync(
            "recipient@example.com",
            "Test subject",
            "private email body",
            CancellationToken.None);

        Assert.DoesNotContain(logger.Messages, message => message.Contains("private email body", StringComparison.Ordinal));
    }

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public Uri? RequestUri { get; private set; }
        public string? ApiKey { get; private set; }
        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Method = request.Method;
            RequestUri = request.RequestUri;
            ApiKey = request.Headers.GetValues("api-key").Single();
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.Created);
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
    }
}
