namespace EGX.Vision.API.Contracts.Requests.Identity;

public sealed record LoginRequest(
    string Email,
    string Password);
