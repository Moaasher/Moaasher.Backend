using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.ResendConfirmation;

public sealed record ResendConfirmationCommand(string Email) : IRequest;
