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
    public async Task ResetPassword_InvalidTokenUsesGenericResponse()
    {
        var identity = new StubIdentityService
        {
            ResetResult = IdentityOperationResult.Failure(["The reset link is invalid or expired."])
        };
        var handler = new ResetPasswordCommandHandler(identity);

        var exception = await Assert.ThrowsAsync<IdentityActionException>(() => handler.Handle(
            new ResetPasswordCommand("person@example.com", "bad-token", "Password123!", "Password123!"),
            CancellationToken.None));

        Assert.Equal("The reset link is invalid or expired.", exception.Title);
        Assert.Equal(["The reset link is invalid or expired."], exception.Errors);
    }

    [Fact]
    public async Task ResetPassword_PreservesPasswordPolicyErrors()
    {
        var identity = new StubIdentityService
        {
            ResetResult = IdentityOperationResult.PasswordPolicyFailure(["Password must contain a digit."])
        };
        var handler = new ResetPasswordCommandHandler(identity);

        var exception = await Assert.ThrowsAsync<IdentityActionException>(() => handler.Handle(
            new ResetPasswordCommand("person@example.com", "valid-token", "weak", "weak"),
            CancellationToken.None));

        Assert.Equal("The new password does not meet the password policy.", exception.Title);
        Assert.Equal(["Password must contain a digit."], exception.Errors);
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
        public Task<IdentityUserData?> FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> ConfirmEmailAsync(Guid id, string token, string fullName, string password, string phoneNumber, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> DeleteUnconfirmedUsersAsync(DateTimeOffset createdBefore, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> GenerateEmailConfirmationTokenAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string?> GeneratePasswordResetTokenAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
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
