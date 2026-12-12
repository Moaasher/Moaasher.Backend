using Microsoft.Extensions.Options;

namespace EGX.Vision.Infrastructure.Email;

public sealed class ResendOptionsValidator : IValidateOptions<ResendOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        ResendOptions value) =>
        string.IsNullOrWhiteSpace(value.ApiKey) || string.IsNullOrWhiteSpace(value.From)
            ? ValidateOptionsResult.Fail("Resend:ApiKey and Resend:From are required.")
            : ValidateOptionsResult.Success;
}
