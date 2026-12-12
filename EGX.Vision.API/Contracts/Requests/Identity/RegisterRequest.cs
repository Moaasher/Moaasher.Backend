namespace EGX.Vision.API.Contracts.Requests.Identity;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    string ConfirmPassword,
    string PhoneNumber);
