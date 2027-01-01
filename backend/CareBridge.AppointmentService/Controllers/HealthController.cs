using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.AppointmentService.Controllers;

[ApiController]
[Route("health")]
[AllowAnonymous]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            service = "CareBridge.AppointmentService",
            status = "Healthy",
            port = 5103,
            timestampUtc = DateTime.UtcNow
        });
    }
}
