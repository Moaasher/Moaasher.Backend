using System.Security.Claims;
using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Infrastructure.Auth;
using Microsoft.AspNetCore.Http;

namespace EGX.Vision.Infrastructure.Tests.Identity;

public sealed class CurrentUserServiceTests
{
    [Fact]
    public void UserId_RolesAndAuthentication_ReadValuesFromCurrentPrincipal()
    {
        var userId = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("sub", userId.ToString()),
            new Claim(ClaimTypes.Role, "Admin"),
            new Claim(ClaimTypes.Role, "Investor")
        ],
        authenticationType: "Bearer"));
        var service = CreateService(principal);

        Assert.Equal(userId, service.UserId);
        Assert.Equal(userId, service.UserIdOrNull);
        Assert.True(service.IsAuthenticated);
        Assert.Equal(["Admin", "Investor"], service.Roles);
    }

    [Fact]
    public void UserId_WhenUnauthenticated_ThrowsAndNullableIdIsEmpty()
    {
        var service = CreateService(new ClaimsPrincipal(new ClaimsIdentity()));

        Assert.Throws<AuthenticationFailedException>(() => service.UserId);
        Assert.Null(service.UserIdOrNull);
        Assert.False(service.IsAuthenticated);
        Assert.Empty(service.Roles);
    }

    private static CurrentUserService CreateService(ClaimsPrincipal principal)
    {
        var context = new DefaultHttpContext
        {
            User = principal
        };
        return new CurrentUserService(new HttpContextAccessor
        {
            HttpContext = context
        });
    }
}
