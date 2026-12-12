using EGX.Vision.Application.Common.Interfaces;
using MediatR;

namespace EGX.Vision.Application.Features.Identity.Commands.Login;

public sealed record LoginCommand(
    string Email,
    string Password) : IRequest<TokenPair>;
