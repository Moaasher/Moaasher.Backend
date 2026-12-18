using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.ConfirmEmail;

public sealed record ConfirmEmailCommand(
    string Email,
    string Code,
    string FullName,
    string Password,
    string ConfirmPassword,
    string PhoneNumber) : IRequest;
