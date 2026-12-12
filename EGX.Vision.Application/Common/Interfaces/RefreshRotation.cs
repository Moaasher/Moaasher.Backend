namespace EGX.Vision.Application.Common.Interfaces;

public sealed record RefreshRotation(
    Guid UserId,
    Guid FamilyId,
    DateTimeOffset SessionExpiresAt);
