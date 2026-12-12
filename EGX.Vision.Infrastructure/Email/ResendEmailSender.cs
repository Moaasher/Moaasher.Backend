using System.Net.Http.Json;
using System.Text.Json.Serialization;
using EGX.Vision.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace EGX.Vision.Infrastructure.Email;

public sealed class ResendEmailSender : IEmailSender
{
    private readonly HttpClient _httpClient;
    private readonly IOptions<ResendOptions> _options;

    public ResendEmailSender(
        HttpClient httpClient,
        IOptions<ResendOptions> resendOptions)
    {
        _httpClient = httpClient;
        _options = resendOptions;
    }

    public async Task SendAsync(
        string recipient,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        var settings = _options.Value;
        if (string.IsNullOrWhiteSpace(settings.ApiKey) || string.IsNullOrWhiteSpace(settings.From))
        {
            throw new InvalidOperationException("Resend configuration is missing. Set Resend:ApiKey and Resend:From.");
        }

        using var response = await _httpClient.PostAsJsonAsync(
            "emails",
            new ResendEmailRequest
            {
                From = settings.From,
                To = [recipient],
                Subject = subject,
                Html = htmlBody
            },
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Resend email request failed with status {(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }
    }

    private sealed class ResendEmailRequest
    {
        [JsonPropertyName("from")]
        public required string From
        {
            get; init;
        }
        [JsonPropertyName("to")]
        public required string[] To
        {
            get; init;
        }
        [JsonPropertyName("subject")]
        public required string Subject
        {
            get; init;
        }
        [JsonPropertyName("html")]
        public required string Html
        {
            get; init;
        }
    }
}
