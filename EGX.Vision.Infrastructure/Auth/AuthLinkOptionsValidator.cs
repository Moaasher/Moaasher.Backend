using Microsoft.Extensions.Options;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class AuthLinkOptionsValidator : IValidateOptions<AuthLinkOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        AuthLinkOptions value) =>
        string.IsNullOrWhiteSpace(value.ClientBaseUrl)
            ? ValidateOptionsResult.Fail("AuthLinks:ClientBaseUrl is required.")
            : ValidateOptionsResult.Success;
}
