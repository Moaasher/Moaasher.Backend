
using EGX.Vision.Application.Features.MarketData.Commands.ImportDailyPrices;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EGX.Vision.API.Controllers;

[ApiController]
[Route("api/daily-prices")]
[Authorize(Roles = "Admin")]
public sealed class DailyPricesImportController : ControllerBase
{
    private readonly ISender _sender;

    public DailyPricesImportController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(5_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 5_000_000)]
    public async Task<IActionResult> Import(
        [FromForm] Guid companyId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file.Length == 0)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "CSV file is required.");
        }

        await using var stream = file.OpenReadStream();

        var result = await _sender.Send(
            new ImportDailyPricesCommand(
                companyId,
                stream,
                Path.GetFileName(file.FileName)),
            cancellationToken);

        return Ok(result);
    }
}
