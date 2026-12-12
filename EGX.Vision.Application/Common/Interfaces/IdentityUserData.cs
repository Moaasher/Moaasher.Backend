namespace EGX.Vision.Application.Common.Interfaces;

public sealed record IdentityUserData(
    Guid Id,
    string Email,
    string FullName,
    bool EmailConfirmed,
    string SecurityStamp,
    bool IsDisabled = false);
