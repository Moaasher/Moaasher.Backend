namespace EGX.Vision.API.Contracts.Requests.Identity;

public sealed record ConfirmEmailRequest(
    Guid UserId,
    string Token,
    string FullName,
    string Password,
    string ConfirmPassword,
    string PhoneNumber);
