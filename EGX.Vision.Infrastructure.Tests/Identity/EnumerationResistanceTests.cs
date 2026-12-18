using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Application.Features.Identity.Commands.Register;
using EGX.Vision.Application.Features.Identity.Commands.ResetPassword;

namespace EGX.Vision.Infrastructure.Tests.Identity;

public sealed class EnumerationResistanceTests
{
    [Fact]
    public async Task Register_DuplicateEmailQueuesNoticeInsteadOfReturningValidationError()
    {
        var identity = new StubIdentityService
        {
            RegisterResult = RegisterResult.AlreadyRegistered()
        };
        var queue = new RecordingRegistrationQueue();
        var handler = new RegisterCommandHandler(identity, queue);

        await handler.Handle(
            new RegisterCommand("person@example.com"),
            CancellationToken.None);

        Assert.Equal("person@example.com", queue.RegistrationNoticeEmail);
        Assert.Null(queue.ConfirmationEmail);
    }

    [Fact]
    public async Task Register_NewEmailQueuesConfirmation()
    {
        var identity = new StubIdentityService
        {
            RegisterResult = RegisterResult.Success(Guid.NewGuid())
        };
        var queue = new RecordingRegistrationQueue();
        var handler = new RegisterCommandHandler(identity, queue);

        await handler.Handle(
            new RegisterCommand("person@example.com"),
            CancellationToken.None);

        Assert.Equal("person@example.com", queue.ConfirmationEmail);
        Assert.Null(queue.RegistrationNoticeEmail);
    }

    [Fact]
    public async Task ResetPassword_InvalidCodeUsesGenericResponse()
    {
        var identity = new StubIdentityService();
        var emailCodes = new StubEmailCodeService();
        var handler = new ResetPasswordCommandHandler(identity, emailCodes);

        var exception = await Assert.ThrowsAsync<IdentityActionException>(() => handler.Handle(
            new ResetPasswordCommand("person@example.com", "123456", "Password123!", "Password123!"),
            CancellationToken.None));

        Assert.Equal("The code is invalid or expired.", exception.Title);
        Assert.Equal(["The code is invalid or expired."], exception.Errors);
    }

    [Fact]
    public async Task ResetPassword_PreservesPasswordPolicyErrorsWithoutDeletingCode()
    {
        var identity = new StubIdentityService
        {
            ResetResult = IdentityOperationResult.PasswordPolicyFailure(["Password must contain a digit."])
        };
        var emailCodes = new StubEmailCodeService
        {
            Verification = new EmailCodeVerification(
                Guid.NewGuid(),
                EmailCodePurpose.ResetPassword,
                "hashed-code")
        };
        var handler = new ResetPasswordCommandHandler(identity, emailCodes);

        var exception = await Assert.ThrowsAsync<IdentityActionException>(() => handler.Handle(
            new ResetPasswordCommand("person@example.com", "123456", "weak", "weak"),
            CancellationToken.None));

        Assert.Equal("The new password does not meet the password policy.", exception.Title);
        Assert.Equal(["Password must contain a digit."], exception.Errors);
        Assert.False(emailCodes.Deleted);
    }

    private sealed class StubEmailCodeService : IEmailCodeService
    {
        public EmailCodeVerification? Verification { get; init; }
        public bool Deleted { get; private set; }

        public Task<string?> IssueAsync(Guid userId, EmailCodePurpose purpose, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(null);

        public Task<EmailCodeVerification?> VerifyAsync(
            Guid userId,
            EmailCodePurpose purpose,
            string code,
            CancellationToken cancellationToken) =>
            Task.FromResult(Verification);

        public Task DeleteAsync(EmailCodeVerification verification, CancellationToken cancellationToken)
        {
            Deleted = true;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingRegistrationQueue : IRegistrationNoticeQueue
    {
        public string? RegistrationNoticeEmail { get; private set; }
        public string? ConfirmationEmail { get; private set; }

        public ValueTask EnqueueRegistrationNoticeAsync(string email, CancellationToken cancellationToken)
        {
            RegistrationNoticeEmail = email;
            return ValueTask.CompletedTask;
        }

        public ValueTask EnqueueConfirmationAsync(string email, CancellationToken cancellationToken)
        {
            ConfirmationEmail = email;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class StubIdentityService : IIdentityService
    {
        public RegisterResult RegisterResult { get; init; } = RegisterResult.Success(Guid.NewGuid());
        public IdentityOperationResult ResetResult { get; init; } = IdentityOperationResult.Success();
        public IReadOnlyList<string> LastOperationErrors => [];

        public Task<RegisterResult> RegisterAsync(string email, CancellationToken cancellationToken) => Task.FromResult(RegisterResult);
        public Task<IdentityUserData?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IdentityUserData?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult<IdentityUserData?>(new IdentityUserData(Guid.NewGuid(), email, "Person", true, "stamp", false));
        public Task<bool> ConfirmEmailAsync(Guid id, string token, string fullName, string password, string phoneNumber, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> DeleteUnconfirmedUsersAsync(DateTimeOffset createdBefore, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> GenerateEmailConfirmationTokenAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> GeneratePasswordResetTokenAsync(string email, CancellationToken cancellationToken) => Task.FromResult<string?>("identity-reset-token");
        public Task<IdentityOperationResult> ResetPasswordAsync(string email, string token, string newPassword, CancellationToken cancellationToken) => Task.FromResult(ResetResult);
        public Task<IdentityUserData?> ValidateCredentialsAsync(string email, string password, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<string>> GetRolesAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> IsAccessTokenCurrentAsync(Guid userId, string securityStamp, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task RevokeAllForUserAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> UpdateSecurityStampAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> UpdateRolesAsync(Guid userId, IReadOnlyList<string> roles, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> SetDisabledAsync(Guid userId, bool disabled, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> CanDisableAdminAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
