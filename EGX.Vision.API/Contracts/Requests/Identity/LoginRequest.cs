using System.ComponentModel.DataAnnotations;

namespace EGX.Vision.API.Contracts.Requests.Identity;

public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    string Password);
