using System.Security.Claims;
using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace EGX.Vision.Infrastructure.Auth;

public sealed class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid UserId => UserIdOrNull
        ?? throw new AuthenticationFailedException("The current request has no authenticated user.");

    public Guid? UserIdOrNull
    {
        get
        {
            if (!IsAuthenticated)
            {
                return null;
            }

            var subject = _httpContextAccessor.HttpContext!.User
                .FindFirstValue("sub");
            return Guid.TryParse(subject, out var userId)
                ? userId
                : null;
        }
    }

    public IReadOnlyList<string> Roles => _httpContextAccessor.HttpContext?.User
        .FindAll(ClaimTypes.Role)
        .Select(claim => claim.Value)
        .ToArray()
        ?? [];

    public bool IsAuthenticated =>
        _httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated == true;
}
