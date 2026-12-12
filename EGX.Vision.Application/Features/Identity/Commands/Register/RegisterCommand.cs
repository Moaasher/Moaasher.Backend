using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.Register;

public sealed record RegisterCommand(
    string Email) : IRequest;
