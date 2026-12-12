using Microsoft.AspNetCore.Identity;

namespace EGX.Vision.Persistence.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
}
