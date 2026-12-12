namespace EGX.Vision.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid UserId { get; }

    Guid? UserIdOrNull { get; }

    IReadOnlyList<string> Roles { get; }

    bool IsAuthenticated { get; }
}
