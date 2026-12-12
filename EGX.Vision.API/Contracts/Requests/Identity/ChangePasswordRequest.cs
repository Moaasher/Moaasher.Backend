namespace EGX.Vision.API.Contracts.Requests.Identity;

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword, string ConfirmPassword);
