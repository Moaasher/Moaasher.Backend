using EGX.Vision.API.Contracts.Requests.Identity;
using EGX.Vision.API.Contracts.Responses.Identity;
using EGX.Vision.Application.Features.Identity.Commands.ConfirmEmail;
using EGX.Vision.Application.Features.Identity.Commands.ForgotPassword;
using EGX.Vision.Application.Features.Identity.Commands.Login;
using EGX.Vision.Application.Features.Identity.Commands.Logout;
using EGX.Vision.Application.Features.Identity.Commands.RefreshToken;
using EGX.Vision.Application.Features.Identity.Commands.Register;
using EGX.Vision.Application.Features.Identity.Commands.ResendConfirmation;
using EGX.Vision.Application.Features.Identity.Commands.ResetPassword;
using EGX.Vision.Application.Features.Identity.Commands.ChangePassword;
using EGX.Vision.Application.Features.Identity.Commands.LogoutAll;
using EGX.Vision.Application.Common.Exceptions;
using EGX.Vision.Application.Common.Interfaces;
using EGX.Vision.Infrastructure.Auth;
using Microsoft.Extensions.Options;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EGX.Vision.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly ISender _sender;
    private readonly LoginAttemptThrottler _loginThrottler;
    private readonly IOptions<JwtOptions> _jwtOptions;
    private readonly EmailRequestThrottler _emailRequestThrottler;

    public AuthController(ISender sender, LoginAttemptThrottler loginThrottler, IOptions<JwtOptions> jwtOptions, EmailRequestThrottler emailRequestThrottler)
    {
        _sender = sender;
        _loginThrottler = loginThrottler;
        _jwtOptions = jwtOptions;
        _emailRequestThrottler = emailRequestThrottler;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-register")]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new RegisterCommand(request.Email),
            cancellationToken);

        Response.Headers.CacheControl = "no-store";

        return Accepted(
            new AuthMessageResponse(
                "Registration completed. Check your email to confirm the account."));
    }

    [HttpPost("confirm-email")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-confirm-email")]
    public async Task<IActionResult> ConfirmEmail(
        ConfirmEmailRequest request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new ConfirmEmailCommand(
                request.UserId,
                request.Token,
                request.FullName,
                request.Password,
                request.ConfirmPassword,
                request.PhoneNumber),
            cancellationToken);

        Response.Headers.CacheControl = "no-store";

        return Ok(new AuthMessageResponse("Email confirmed. You can now sign in."));
    }

    [HttpPost("resend-confirmation")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-resend-confirmation")]
    public async Task<IActionResult> ResendConfirmation(
        EmailRequest request,
        CancellationToken cancellationToken)
    {
        if (_emailRequestThrottler.TryAcquire("resend-confirmation", request.Email))
            await _sender.Send(new ResendConfirmationCommand(request.Email), cancellationToken);

        Response.Headers.CacheControl = "no-store";

        return Accepted(
            new AuthMessageResponse(
                "If the account exists and needs confirmation, an email has been sent."));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-login")]
    public async Task<IActionResult> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var clientIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        TokenPair result;
        if (_loginThrottler.IsTemporarilyBlocked(request.Email))
            throw new AuthenticationFailedException("Invalid email or password, or the account is not confirmed.");
        var delay = _loginThrottler.GetDelay(request.Email, _jwtOptions.Value.FailedLoginBaseDelayMilliseconds, _jwtOptions.Value.FailedLoginMaxDelayMilliseconds);
        if (delay > TimeSpan.Zero) await Task.Delay(delay, cancellationToken);
        if (!await _loginThrottler.TryAcquireAsync(request.Email, cancellationToken))
            throw new AuthenticationFailedException("Invalid email or password, or the account is not confirmed.");
        try
        {
            result = await _sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken);
            _loginThrottler.RecordSuccess(request.Email);
        }
        catch (AuthenticationFailedException)
        {
            _loginThrottler.RecordFailure(request.Email, clientIp);
            await Task.Delay(_loginThrottler.GetDelay(request.Email, _jwtOptions.Value.FailedLoginBaseDelayMilliseconds, _jwtOptions.Value.FailedLoginMaxDelayMilliseconds), cancellationToken);
            throw;
        }
        finally
        {
            _loginThrottler.Release(request.Email);
        }
        Response.Headers.CacheControl = "no-store";

        return Ok(
            new LoginResponse(
                result.AccessToken,
                result.AccessTokenExpiresAt,
                result.RefreshToken,
                result.RefreshTokenExpiresAt));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-refresh")]
    public async Task<IActionResult> Refresh(
        RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new RefreshTokenCommand(request.RefreshToken),
            cancellationToken);
        Response.Headers.CacheControl = "no-store";

        return Ok(
            new LoginResponse(
                result.AccessToken,
                result.AccessTokenExpiresAt,
                result.RefreshToken,
                result.RefreshTokenExpiresAt));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-logout")]
    public async Task<IActionResult> Logout(
        LogoutRequest request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new LogoutCommand(request.RefreshToken),
            cancellationToken);

        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        EmailRequest request,
        CancellationToken cancellationToken)
    {
        if (_emailRequestThrottler.TryAcquire("forgot-password", request.Email))
            await _sender.Send(new ForgotPasswordCommand(request.Email), cancellationToken);

        Response.Headers.CacheControl = "no-store";

        return Accepted(
            new AuthMessageResponse(
                "If the account exists, password reset instructions have been sent."));
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-reset-password")]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new ResetPasswordCommand(
                request.Email,
                request.Token,
                request.NewPassword,
                request.ConfirmPassword),
            cancellationToken);

        Response.Headers.CacheControl = "no-store";

        return Ok(new AuthMessageResponse("Password has been reset successfully."));
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (request.NewPassword != request.ConfirmPassword)
            return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]> { ["ConfirmPassword"] = ["Passwords do not match."] }));
        await _sender.Send(new ChangePasswordCommand(request.CurrentPassword, request.NewPassword), cancellationToken);
        return NoContent();
    }

    [HttpPost("logout-all")]
    public async Task<IActionResult> LogoutAll(CancellationToken cancellationToken)
    {
        await _sender.Send(new LogoutAllCommand(), cancellationToken);
        return NoContent();
    }
}
