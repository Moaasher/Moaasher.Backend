namespace EGX.Vision.API.Contracts.Requests.Identity;

public sealed record ConfirmEmailRequest(
    string Email,
    string Code,
    string FullName,
    string Password,
    string ConfirmPassword,
    string PhoneNumber);
