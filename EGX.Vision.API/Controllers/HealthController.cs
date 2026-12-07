
using Microsoft.AspNetCore.Mvc;

namespace EGX.Vision.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "Healthy",
            message = "EGX.Vision API is running",
            timestamp = DateTime.UtcNow
        });
    }
}
