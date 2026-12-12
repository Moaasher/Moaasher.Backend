using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.SetUserDisabled;

public sealed record SetUserDisabledCommand(Guid UserId, bool Disabled) : IRequest;
