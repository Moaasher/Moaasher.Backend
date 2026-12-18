namespace EGX.Vision.API.Contracts.Requests.Identity;

public sealed record ResetPasswordRequest(
    string Email,
    string Code,
    string NewPassword,
    string ConfirmPassword);
