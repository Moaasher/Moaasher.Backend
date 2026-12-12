namespace EGX.Vision.Persistence.Identity;

public sealed class RefreshToken
{
    public Guid Id
    {
        get; set;
    }
    public Guid UserId
    {
        get; set;
    }
    public Guid FamilyId
    {
        get; set;
    }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt
    {
        get; set;
    }
    public DateTimeOffset SessionExpiresAt
    {
        get; set;
    }
    public DateTimeOffset? RevokedAt
    {
        get; set;
    }
    public string? ReplacedByTokenHash
    {
        get; set;
    }
}
