using System.Net;
using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Infrastructure.Auth;
using Microsoft.Extensions.Options;
namespace EGX.Vision.Infrastructure.Email;

public sealed class AuthEmailService : IAuthEmailService
{
    private readonly IEmailSender _emailSender;
    private readonly IOptions<AuthLinkOptions> _authLinkOptions;

    public AuthEmailService(
        IEmailSender emailSender,
        IOptions<AuthLinkOptions> authLinkOptions)
    {
        _emailSender = emailSender;
        _authLinkOptions = authLinkOptions;
    }

    public Task SendConfirmationCodeAsync(
        string email,
        string code,
        CancellationToken cancellationToken)
    {
        var url = $"{_authLinkOptions.Value.ClientBaseUrl.TrimEnd('/')}/confirm-email";
        var htmlBody =
            $"<p>Your email confirmation code is <strong>{WebUtility.HtmlEncode(code)}</strong>.</p>" +
            $"<p><a href=\"{WebUtility.HtmlEncode(url)}\">Confirm your email address</a></p>";
        return _emailSender.SendAsync(
            email,
            "Confirm your Moasher account",
            htmlBody,
            cancellationToken);
    }

    public Task SendPasswordResetCodeAsync(
        string email,
        string code,
        CancellationToken cancellationToken)
    {
        var url = $"{_authLinkOptions.Value.ClientBaseUrl.TrimEnd('/')}/reset-password";
        var htmlBody =
            $"<p>Your password reset code is <strong>{WebUtility.HtmlEncode(code)}</strong>.</p>" +
            $"<p><a href=\"{WebUtility.HtmlEncode(url)}\">Reset your password</a></p>";
        return _emailSender.SendAsync(
            email,
            "Reset your Moasher password",
            htmlBody,
            cancellationToken);
    }

    public Task SendRegistrationAttemptNoticeAsync(
        string email,
        CancellationToken cancellationToken)
    {
        return _emailSender.SendAsync(
            email,
            "A registration attempt used your email",
            "<p>Someone tried to register using this email address. " +
            "If this was not you, you can ignore this message.</p>",
            cancellationToken);
    }

}
