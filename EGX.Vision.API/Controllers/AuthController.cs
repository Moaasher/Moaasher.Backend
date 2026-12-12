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
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EGX.Vision.API.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class AuthController : ControllerBase
{
    private readonly ISender _sender;

    public AuthController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("register")]
    [EnableRateLimiting("auth-register")]
    public async Task<IActionResult> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new RegisterCommand(
                request.FullName,
                request.Email,
                request.Password,
                request.ConfirmPassword,
                request.PhoneNumber),
            cancellationToken);

        Response.Headers.CacheControl = "no-store";

        return Accepted(
            new AuthMessageResponse(
                "Registration completed. Check your email to confirm the account."));
    }

    [HttpPost("confirm-email")]
    [EnableRateLimiting("auth-confirm-email")]
    public async Task<IActionResult> ConfirmEmail(
        ConfirmEmailRequest request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(
            new ConfirmEmailCommand(
                request.UserId,
                request.Token),
            cancellationToken);

        Response.Headers.CacheControl = "no-store";

        return Ok(new AuthMessageResponse("Email confirmed. You can now sign in."));
    }

    [HttpPost("resend-confirmation")]
    [EnableRateLimiting("auth-resend-confirmation")]
    public async Task<IActionResult> ResendConfirmation(
        EmailRequest request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(new ResendConfirmationCommand(request.Email), cancellationToken);

        Response.Headers.CacheControl = "no-store";

        return Accepted(
            new AuthMessageResponse(
                "If the account exists and needs confirmation, an email has been sent."));
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth-login")]
    public async Task<IActionResult> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new LoginCommand(
                request.Email,
                request.Password),
            cancellationToken);
        Response.Headers.CacheControl = "no-store";

        return Ok(
            new LoginResponse(
                result.AccessToken,
                result.AccessTokenExpiresAt,
                result.RefreshToken,
                result.RefreshTokenExpiresAt));
    }

    [HttpPost("refresh")]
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
    [EnableRateLimiting("auth-forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        EmailRequest request,
        CancellationToken cancellationToken)
    {
        await _sender.Send(new ForgotPasswordCommand(request.Email), cancellationToken);

        Response.Headers.CacheControl = "no-store";

        return Accepted(
            new AuthMessageResponse(
                "If the account exists, password reset instructions have been sent."));
    }

    [HttpPost("reset-password")]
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
}
