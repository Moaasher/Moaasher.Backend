namespace EGX.Vision.Application.Common.Interfaces;

public interface IEmailCodeService
{
    Task<string?> IssueAsync(
        Guid userId,
        EmailCodePurpose purpose,
        CancellationToken cancellationToken);

    Task<EmailCodeVerification?> VerifyAsync(
        Guid userId,
        EmailCodePurpose purpose,
        string code,
        CancellationToken cancellationToken);

    Task DeleteAsync(
        EmailCodeVerification verification,
        CancellationToken cancellationToken);
}
