namespace EGX.Vision.Application.Common.Interfaces;

public sealed record EmailCodeVerification(
    Guid UserId,
    EmailCodePurpose Purpose,
    string CodeHash);
