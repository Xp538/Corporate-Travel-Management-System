using Microsoft.AspNetCore.Mvc;

namespace TravelManagement.Api.Controllers;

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
            service = "Corporate Travel Management API",
            timestampUtc = DateTime.UtcNow
        });
    }
}
