using System.Net;
using System.Text;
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

    public Task SendConfirmationAsync(
        Guid userId,
        string email,
        string token,
        CancellationToken cancellationToken)
    {
        var encoded = EncodeToken(token);
        var url =
            $"{_authLinkOptions.Value.ClientBaseUrl.TrimEnd('/')}/confirm-email" +
            $"#userId={Uri.EscapeDataString(userId.ToString())}&token={encoded}";
        var htmlBody =
            "<p>Hello,</p>" +
            $"<p><a href=\"{WebUtility.HtmlEncode(url)}\">Confirm your email address</a></p>";
        return _emailSender.SendAsync(
            email,
            "Confirm your Moasher account",
            htmlBody,
            cancellationToken);
    }

    public Task SendPasswordResetAsync(
        string email,
        string token,
        CancellationToken cancellationToken)
    {
        var encoded = EncodeToken(token);
        var url =
            $"{_authLinkOptions.Value.ClientBaseUrl.TrimEnd('/')}/reset-password" +
            $"#email={Uri.EscapeDataString(email)}&token={encoded}";
        return _emailSender.SendAsync(
            email,
            "Reset your Moasher password",
            $"<p><a href=\"{WebUtility.HtmlEncode(url)}\">Reset your password</a></p>",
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

    private static string EncodeToken(string token)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(token))
            .TrimEnd('=')
            .Replace(
                '+',
                '-')
            .Replace(
                '/',
                '_');
    }
}
