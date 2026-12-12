using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.Register;

public sealed record RegisterCommand(
    string FullName,
    string Email,
    string Password,
    string ConfirmPassword,
    string PhoneNumber) : IRequest;
