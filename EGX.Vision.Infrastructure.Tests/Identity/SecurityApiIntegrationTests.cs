using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Infrastructure.Auth;
using EGX.Vision.Persistence;
using EGX.Vision.Persistence.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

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
        var result = await identity.ResetPasswordAsync(login.Email, resetToken!, "New-Password123!", CancellationToken.None);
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
        var code = await WaitForCodeAsync(email);
        var confirm = await _client.PostAsJsonAsync("/api/auth/confirm-email", new
        {
            email,
            code,
            fullName = "Confirmed Person",
            password = "Confirmed-Password123!",
            confirmPassword = "Confirmed-Password123!",
            phoneNumber = "+20123456789"
        });
        var confirmationBody = await confirm.Content.ReadAsStringAsync();
        Assert.True(confirm.StatusCode == HttpStatusCode.OK, $"Confirmation failed with {(int)confirm.StatusCode}: {confirmationBody}");
        using var confirmedScope = _factory.Services.CreateScope();
        var confirmedIdentity = confirmedScope.ServiceProvider.GetRequiredService<IIdentityService>();
        Assert.True((await confirmedIdentity.FindByEmailAsync(email, CancellationToken.None))!.EmailConfirmed);
        Assert.NotNull(await LoginResponse(email, "Confirmed-Password123!"));
    }

    [Fact]
    public async Task ResetPassword_UsesEmailCodeAndWeakPasswordDoesNotConsumeCode()
    {
        var user = await CreateUser("Investor");
        var forgot = await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email = user.Email });
        Assert.Equal(HttpStatusCode.Accepted, forgot.StatusCode);
        var code = await WaitForCodeAsync(user.Email!);

        var weakPassword = await _client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email = user.Email,
            code,
            newPassword = "WeakPassword123",
            confirmPassword = "WeakPassword123"
        });
        Assert.Equal(HttpStatusCode.BadRequest, weakPassword.StatusCode);

        var reset = await _client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email = user.Email,
            code,
            newPassword = "New-Password123!",
            confirmPassword = "New-Password123!"
        });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        Assert.Null(await LoginResponse(user.Email!, "Current-Password123!"));
        Assert.NotNull(await LoginResponse(user.Email!, "New-Password123!"));
    }

    [Fact]
    public async Task ResetPassword_UnknownWrongAndExpiredCodesUseSameGenericError()
    {
        var user = await CreateUser("Investor");
        await _client.PostAsJsonAsync("/api/auth/forgot-password", new { email = user.Email });
        var code = await WaitForCodeAsync(user.Email!);
        var wrongCode = code == "000000" ? "000001" : "000000";

        var wrongResponse = await _client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email = user.Email,
            code = wrongCode,
            newPassword = "New-Password123!",
            confirmPassword = "New-Password123!"
        });
        var unknownResponse = await _client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email = NewEmail(),
            code,
            newPassword = "New-Password123!",
            confirmPassword = "New-Password123!"
        });

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await dbContext.EmailCodes
                .Where(entry => entry.UserId == user.Id && entry.Purpose == EmailCodePurpose.ResetPassword)
                .ExecuteUpdateAsync(setters => setters.SetProperty(
                    entry => entry.ExpiresAt,
                    DateTimeOffset.UtcNow.AddMinutes(-1)));
        }
        var expiredResponse = await _client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            email = user.Email,
            code,
            newPassword = "New-Password123!",
            confirmPassword = "New-Password123!"
        });

        var wrongError = await ReadIdentityErrorAsync(wrongResponse);
        var unknownError = await ReadIdentityErrorAsync(unknownResponse);
        var expiredError = await ReadIdentityErrorAsync(expiredResponse);
        Assert.Equal(HttpStatusCode.BadRequest, wrongResponse.StatusCode);
        Assert.Equal(wrongError.Title, unknownError.Title);
        Assert.Equal(wrongError.Errors, unknownError.Errors);
        Assert.Equal(wrongError.Title, expiredError.Title);
        Assert.Equal(wrongError.Errors, expiredError.Errors);
        Assert.Equal("The code is invalid or expired.", wrongError.Title);
    }

    [Fact]
    public async Task EmailCode_RejectsCorrectCodeAfterFiveConcurrentWrongAttempts()
    {
        var user = await CreateUser("Investor");
        string? code;
        using (var scope = _factory.Services.CreateScope())
        {
            var codes = scope.ServiceProvider.GetRequiredService<IEmailCodeService>();
            code = await codes.IssueAsync(user.Id, EmailCodePurpose.ResetPassword, CancellationToken.None);
        }
        Assert.NotNull(code);
        var wrongCode = code == "000000" ? "000001" : "000000";
        var attempts = Enumerable.Range(0, 10).Select(async _ =>
        {
            using var scope = _factory.Services.CreateScope();
            var codes = scope.ServiceProvider.GetRequiredService<IEmailCodeService>();
            return await codes.VerifyAsync(
                user.Id,
                EmailCodePurpose.ResetPassword,
                wrongCode,
                CancellationToken.None);
        });

        Assert.All(await Task.WhenAll(attempts), Assert.Null);
        using (var scope = _factory.Services.CreateScope())
        {
            var codes = scope.ServiceProvider.GetRequiredService<IEmailCodeService>();
            Assert.Null(await codes.VerifyAsync(
                user.Id,
                EmailCodePurpose.ResetPassword,
                code!,
                CancellationToken.None));
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var stored = await dbContext.EmailCodes.SingleAsync(
                entry => entry.UserId == user.Id && entry.Purpose == EmailCodePurpose.ResetPassword);
            Assert.Equal(EmailCodeService.MaximumAttempts, stored.Attempts);
        }
    }

    [Fact]
    public async Task EmailCode_AllowsAtMostFiveSendsPerHourPerPurpose()
    {
        var user = await CreateUser("Investor");
        using var scope = _factory.Services.CreateScope();
        var codes = scope.ServiceProvider.GetRequiredService<IEmailCodeService>();

        for (var i = 0; i < EmailCodeService.MaximumSendsPerHour; i++)
            Assert.Matches("^[0-9]{6}$", await codes.IssueAsync(
                user.Id,
                EmailCodePurpose.ResetPassword,
                CancellationToken.None));

        Assert.Null(await codes.IssueAsync(
            user.Id,
            EmailCodePurpose.ResetPassword,
            CancellationToken.None));
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stored = await dbContext.EmailCodes.SingleAsync(
            entry => entry.UserId == user.Id && entry.Purpose == EmailCodePurpose.ResetPassword);
        Assert.Equal(EmailCodeService.MaximumSendsPerHour, stored.RecentSendTimes.Length);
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

    private async Task<string> WaitForCodeAsync(string email)
    {
        for (var i = 0; i < 200; i++)
        {
            var message = _factory.EmailSender.Messages.LastOrDefault(
                item => string.Equals(item.Recipient, email, StringComparison.OrdinalIgnoreCase));
            if (message is not null)
            {
                var match = Regex.Match(message.HtmlBody, "(?<![0-9])[0-9]{6}(?![0-9])");
                if (match.Success)
                    return match.Value;
            }
            await Task.Delay(25);
        }

        Assert.Fail($"No email code was sent to {email}.");
        return string.Empty;
    }

    private static async Task<(string Title, string[] Errors)> ReadIdentityErrorAsync(HttpResponseMessage response)
    {
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;
        return (
            root.GetProperty("title").GetString()!,
            root.GetProperty("errors").EnumerateArray().Select(error => error.GetString()!).ToArray());
    }

    private static string NewEmail() => $"integration-{Guid.NewGuid():N}@example.invalid";

    public void Dispose() => _client.Dispose();

    private sealed record LoginResult(string AccessToken, string RefreshToken, string Email = "", string Password = "", Guid UserId = default);
}
