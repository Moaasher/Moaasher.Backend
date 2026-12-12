namespace EGX.Vision.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenIdleDays { get; set; } = 7;

    public int RefreshTokenAbsoluteDays { get; set; } = 30;
    public int FailedLoginBaseDelayMilliseconds { get; set; } = 250;
    public int FailedLoginMaxDelayMilliseconds { get; set; } = 5000;
    public int FailedLoginDelayWindowMinutes { get; set; } = 15;
}
