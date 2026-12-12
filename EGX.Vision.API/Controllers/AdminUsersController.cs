using EGX.Vision.API.Contracts.Requests.Identity;
using EGX.Vision.Application.Features.Identity.Commands.SetUserDisabled;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGX.Vision.API.Controllers;

[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = "Admin")]
public sealed class AdminUsersController(ISender sender) : ControllerBase
{
    [HttpPut("{userId:guid}/status")]
    public async Task<IActionResult> SetStatus(Guid userId, SetUserDisabledRequest request, CancellationToken cancellationToken)
    {
        await sender.Send(new SetUserDisabledCommand(userId, request.IsDisabled), cancellationToken);
        return NoContent();
    }
}
