using Microsoft.Extensions.Options;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class AuthLinkOptionsValidator(bool isDevelopment) : IValidateOptions<AuthLinkOptions>
{
    public ValidateOptionsResult Validate(string? name, AuthLinkOptions value)
    {
        if (!Uri.TryCreate(value.ClientBaseUrl, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https"))
            return ValidateOptionsResult.Fail("AuthLinks:ClientBaseUrl must be an absolute HTTP(S) URL.");
        if (uri.Scheme == Uri.UriSchemeHttps && !uri.IsDefaultPort && uri.Port is < 1 or > 65535)
            return ValidateOptionsResult.Fail("AuthLinks:ClientBaseUrl has an invalid port.");
        if (!isDevelopment && uri.Scheme != Uri.UriSchemeHttps)
            return ValidateOptionsResult.Fail("AuthLinks:ClientBaseUrl must use HTTPS outside Development.");
        return ValidateOptionsResult.Success;
    }
}
