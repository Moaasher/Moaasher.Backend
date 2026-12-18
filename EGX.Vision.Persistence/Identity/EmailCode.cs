using EGX.Vision.Application.Common.Interfaces;

namespace EGX.Vision.Persistence.Identity;

public sealed class EmailCode
{
    public Guid UserId { get; set; }
    public EmailCodePurpose Purpose { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public DateTimeOffset[] RecentSendTimes { get; set; } = [];
}
