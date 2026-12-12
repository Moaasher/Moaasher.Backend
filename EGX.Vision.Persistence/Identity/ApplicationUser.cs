using Microsoft.AspNetCore.Identity;

namespace EGX.Vision.Persistence.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public bool IsDisabled { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
