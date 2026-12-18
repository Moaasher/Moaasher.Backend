using System.Net.Http.Json;
using System.Text.Json.Serialization;
using EGX.Vision.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace EGX.Vision.Infrastructure.Email;

public sealed class BrevoEmailSender : IEmailSender
{
    private readonly HttpClient _httpClient;
    private readonly BrevoOptions _options;

    public BrevoEmailSender(HttpClient httpClient, IOptions<BrevoOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _httpClient.DefaultRequestHeaders.Add("api-key", _options.ApiKey);
    }

    public async Task SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            "v3/smtp/email",
            new BrevoEmailRequest
            {
                Sender = new BrevoSender
                {
                    Email = _options.SenderEmail,
                    Name = _options.SenderName
                },
                To = [new BrevoRecipient { Email = recipient }],
                Subject = subject,
                HtmlContent = htmlBody
            },
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Brevo email request failed with status {(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }
    }

    private sealed class BrevoEmailRequest
    {
        [JsonPropertyName("sender")]
        public required BrevoSender Sender { get; init; }

        [JsonPropertyName("to")]
        public required BrevoRecipient[] To { get; init; }

        [JsonPropertyName("subject")]
        public required string Subject { get; init; }

        [JsonPropertyName("htmlContent")]
        public required string HtmlContent { get; init; }
    }

    private sealed class BrevoSender
    {
        [JsonPropertyName("email")]
        public required string Email { get; init; }

        [JsonPropertyName("name")]
        public required string Name { get; init; }
    }

    private sealed class BrevoRecipient
    {
        [JsonPropertyName("email")]
        public required string Email { get; init; }
    }
}
