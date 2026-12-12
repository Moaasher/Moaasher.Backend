using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.ConfirmEmail;

public sealed record ConfirmEmailCommand(
    Guid UserId,
    string Token,
    string FullName,
    string Password,
    string ConfirmPassword,
    string PhoneNumber) : IRequest;
