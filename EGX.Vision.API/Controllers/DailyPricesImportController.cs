
using EGX.Vision.Application.Features.MarketData.Commands.ImportDailyPrices;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EGX.Vision.API.Controllers;

[ApiController]
[Route("api/daily-prices")]
public sealed class DailyPricesImportController : ControllerBase
{
    private readonly ISender _sender;

    public DailyPricesImportController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Import(
        [FromForm] Guid companyId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest("CSV file is required.");

        await using var stream = file.OpenReadStream();

        var result = await _sender.Send(
            new ImportDailyPricesCommand(companyId, stream, Path.GetFileName(file.FileName)),
            cancellationToken);

        return Ok(result);
    }
}
