using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Infrastructure.Auth;
using EGX.Vision.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.WebUtilities;

namespace EGX.Vision.Infrastructure.Tests.Identity;

[Collection(SecurityApiCollection.Name)]
public sealed class SecurityApiIntegrationTests : IClassFixture<SecurityApiFactory>, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly SecurityApiFactory _factory;
    private readonly HttpClient _client;

    public SecurityApiIntegrationTests(SecurityApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AccessToken_IsRejectedAfterLogout()
    {
        var login = await CreateAndLoginUser("Investor");
        var response = await _client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = login.RefreshToken });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorized(HttpMethod.Post, "/api/auth/logout-all", login.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task AccessToken_IsRejectedAfterPasswordReset()
    {
        var login = await CreateAndLoginUser("Investor");
        using var scope = _factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var resetToken = await identity.GeneratePasswordResetTokenAsync(login.Email, CancellationToken.None);
        Assert.NotNull(resetToken);
        var result = await identity.ResetPasswordAsync(login.Email, Encode(resetToken), "New-Password123!", CancellationToken.None);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors));
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorized(HttpMethod.Post, "/api/auth/logout-all", login.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task AccessToken_IsRejectedAfterPasswordChange()
    {
        var login = await CreateAndLoginUser("Investor");
        var response = await SendAuthorized(HttpMethod.Post, "/api/auth/change-password", login.AccessToken,
            new { currentPassword = login.Password, newPassword = "New-Password123!", confirmPassword = "New-Password123!" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorized(HttpMethod.Post, "/api/auth/logout-all", login.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task AccessToken_IsRejectedAfterRoleChange()
    {
        var login = await CreateAndLoginUser("Investor");
        using var scope = _factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        Assert.True(await identity.UpdateRolesAsync(login.UserId, ["Admin"], CancellationToken.None));
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorized(HttpMethod.Post, "/api/auth/logout-all", login.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task AccessToken_IsRejectedAndRefreshFailsAfterUserDisable()
    {
        var login = await CreateAndLoginUser("Investor");
        var admin = await Login(SecurityApiFactory.BootstrapEmail, SecurityApiFactory.BootstrapPassword);
        var response = await SendAuthorized(HttpMethod.Put, $"/api/admin/users/{login.UserId}/status", admin.AccessToken, new { isDisabled = true });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await SendAuthorized(HttpMethod.Post, "/api/auth/logout-all", login.AccessToken)).StatusCode);
        var refresh = await _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = login.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task ExistingSession_RemainsValidWhenAccountWideGuessingLimitIsReached()
    {
        var login = await CreateAndLoginUser("Admin");
        using var scope = _factory.Services.CreateScope();
        var throttle = scope.ServiceProvider.GetRequiredService<LoginAttemptThrottler>();
        for (var i = 0; i < LoginAttemptThrottler.AccountFailureLimit; i++)
            throttle.RecordFailure(login.Email, $"198.51.100.{i + 1}");

        Assert.True(throttle.IsTemporarilyBlocked(login.Email));
        Assert.Equal(HttpStatusCode.NoContent, (await SendAuthorized(HttpMethod.Post, "/api/auth/logout-all", login.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task RegisterThenConfirm_SetsPasswordAndProfileOnlyAfterConfirmation()
    {
        var email = NewEmail();
        var register = await _client.PostAsJsonAsync("/api/auth/register", new { email });
        Assert.Equal(HttpStatusCode.Accepted, register.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var identity = scope.ServiceProvider.GetRequiredService<IIdentityService>();
        var user = await WaitForUser(identity, email);
        Assert.NotNull(user);
        Assert.False(user!.EmailConfirmed);
        Assert.Null(await LoginResponse(email, "Pending-Password123!"));
        var confirmationToken = await identity.GenerateEmailConfirmationTokenAsync(email, CancellationToken.None);
        Assert.NotNull(confirmationToken);
        var rawToken = confirmationToken!;
        var protectedToken = Encode(rawToken);
        var confirm = await _client.PostAsJsonAsync("/api/auth/confirm-email", new
        {
            userId = user.Id,
            token = protectedToken,
            fullName = "Confirmed Person",
            password = "Confirmed-Password123!",
            confirmPassword = "Confirmed-Password123!",
            phoneNumber = "+20123456789"
        });
        var confirmationBody = await confirm.Content.ReadAsStringAsync();
        Assert.True(confirm.StatusCode == HttpStatusCode.OK, $"Confirmation failed with {(int)confirm.StatusCode}: {confirmationBody}");
        Assert.NotNull(await LoginResponse(email, "Confirmed-Password123!"));
    }

    [Fact]
    public async Task ChangePassword_WithWrongCurrentPassword_IsRejected()
    {
        var login = await CreateAndLoginUser("Investor");
        var response = await SendAuthorized(HttpMethod.Post, "/api/auth/change-password", login.AccessToken,
            new { currentPassword = "Wrong-Password123!", newPassword = "New-Password123!", confirmPassword = "New-Password123!" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotDisableSelf()
    {
        var admin = await Login(SecurityApiFactory.BootstrapEmail, SecurityApiFactory.BootstrapPassword);
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(SecurityApiFactory.BootstrapEmail);
        Assert.NotNull(user);
        var response = await SendAuthorized(HttpMethod.Put, $"/api/admin/users/{user!.Id}/status", admin.AccessToken, new { isDisabled = true });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotDisableTheLastAdmin()
    {
        var admin = await Login(SecurityApiFactory.BootstrapEmail, SecurityApiFactory.BootstrapPassword);
        var user = await CreateUser("Admin");
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var admins = await users.GetUsersInRoleAsync("Admin");
        var removedFromAdmin = new List<ApplicationUser>();
        try
        {
            foreach (var existing in admins.Where(existing => existing.Id != user.Id))
            {
                Assert.True((await users.RemoveFromRoleAsync(existing, "Admin")).Succeeded);
                removedFromAdmin.Add(existing);
            }
            var response = await SendAuthorized(HttpMethod.Put, $"/api/admin/users/{user.Id}/status", admin.AccessToken, new { isDisabled = true });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        finally
        {
            foreach (var existing in removedFromAdmin)
                await users.AddToRoleAsync(existing, "Admin");
        }
    }

    [Fact]
    public async Task ForgotAndResend_ReturnSameAcceptedResponseForExistingAndUnknownEmails()
    {
        var user = await CreateUser("Investor");
        var unknown = NewEmail();
        foreach (var route in new[] { "/api/auth/forgot-password", "/api/auth/resend-confirmation" })
        {
            var existingResponse = await _client.PostAsJsonAsync(route, new { email = user.Email });
            var unknownResponse = await _client.PostAsJsonAsync(route, new { email = unknown });
            Assert.Equal(HttpStatusCode.Accepted, existingResponse.StatusCode);
            Assert.Equal(HttpStatusCode.Accepted, unknownResponse.StatusCode);
            Assert.Equal(await existingResponse.Content.ReadAsStringAsync(), await unknownResponse.Content.ReadAsStringAsync());
        }
    }

    private async Task<LoginResult> CreateAndLoginUser(string role)
    {
        var email = NewEmail();
        var password = "Current-Password123!";
        var user = await CreateUser(role, email, password);
        var login = await Login(email, password);
        return login with { Email = email, Password = password, UserId = user.Id };
    }

    private async Task<ApplicationUser> CreateUser(string role, string? email = null, string password = "Current-Password123!")
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email ?? NewEmail(),
            UserName = email ?? NewEmail(),
            FullName = "Integration User",
            EmailConfirmed = true,
            CreatedAt = DateTimeOffset.UtcNow
        };
        user.UserName = user.Email;
        var created = await users.CreateAsync(user, password);
        Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(error => error.Description)));
        var assigned = await users.AddToRoleAsync(user, role);
        Assert.True(assigned.Succeeded, string.Join("; ", assigned.Errors.Select(error => error.Description)));
        return user;
    }

    private async Task<LoginResult> Login(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { email, password });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"Login failed with {(int)response.StatusCode}: {body}");
        return JsonSerializer.Deserialize<LoginResult>(body, JsonOptions)!;
    }

    private async Task<LoginResult?> LoginResponse(string email, string password)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { email, password });
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<LoginResult>(JsonOptions);
    }

    private async Task<HttpResponseMessage> SendAuthorized(HttpMethod method, string path, string accessToken, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await _client.SendAsync(request);
    }

    private static async Task<IdentityUserData?> WaitForUser(IIdentityService identity, string email)
    {
        for (var i = 0; i < 30; i++)
        {
            var user = await identity.FindByEmailAsync(email, CancellationToken.None);
            if (user is not null) return user;
            await Task.Delay(25);
        }
        return null;
    }

    private static string NewEmail() => $"integration-{Guid.NewGuid():N}@example.invalid";

    private static string Encode(string token) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

    public void Dispose() => _client.Dispose();

    private sealed record LoginResult(string AccessToken, string RefreshToken, string Email = "", string Password = "", Guid UserId = default);
}
