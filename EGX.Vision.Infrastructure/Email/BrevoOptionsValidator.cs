using Microsoft.Extensions.Options;

namespace EGX.Vision.Infrastructure.Email;

public sealed class BrevoOptionsValidator : IValidateOptions<BrevoOptions>
{
    public ValidateOptionsResult Validate(string? name, BrevoOptions value) =>
        string.IsNullOrWhiteSpace(value.ApiKey)
        || string.IsNullOrWhiteSpace(value.SenderEmail)
        || string.IsNullOrWhiteSpace(value.SenderName)
            ? ValidateOptionsResult.Fail(
                "Brevo:ApiKey, Brevo:SenderEmail, and Brevo:SenderName are required.")
            : ValidateOptionsResult.Success;
}
