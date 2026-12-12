using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.ChangePassword;

public sealed record ChangePasswordCommand(string CurrentPassword, string NewPassword) : IRequest;
