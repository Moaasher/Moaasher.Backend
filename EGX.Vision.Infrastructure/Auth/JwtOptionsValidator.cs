using Microsoft.Extensions.Options;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(
        string? name,
        JwtOptions value) =>
        string.IsNullOrWhiteSpace(value.Issuer) ||
        string.IsNullOrWhiteSpace(value.Audience) ||
        string.IsNullOrWhiteSpace(value.SigningKey) ||
        value.SigningKey.Length < 32 ||
        value.AccessTokenMinutes < 1 ||
        value.RefreshTokenIdleDays < 1 ||
        value.RefreshTokenAbsoluteDays < 1 ||
        value.FailedLoginBaseDelayMilliseconds < 1 ||
        value.FailedLoginMaxDelayMilliseconds < value.FailedLoginBaseDelayMilliseconds ||
        value.FailedLoginDelayWindowMinutes < 1
            ? ValidateOptionsResult.Fail(
                "Jwt:Issuer, Jwt:Audience, and a signing key of at least 32 characters " +
                "are required; token lifetimes and login throttle options must be positive.")
            : ValidateOptionsResult.Success;
}
