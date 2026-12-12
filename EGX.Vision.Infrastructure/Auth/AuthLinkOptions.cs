namespace EGX.Vision.Infrastructure.Auth;

public sealed class AuthLinkOptions
{
    public const string SectionName = "AuthLinks";

    public string ClientBaseUrl { get; set; } = "";
}
