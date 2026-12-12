using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.Logout;

public sealed record LogoutCommand(string RefreshToken) : IRequest;
