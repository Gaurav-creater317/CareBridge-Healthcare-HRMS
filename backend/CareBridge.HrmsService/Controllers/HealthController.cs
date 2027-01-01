using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.HrmsService.Controllers;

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
            service = "CareBridge.HrmsService",
            status = "Healthy",
            port = 5106,
            timestampUtc = DateTime.UtcNow
        });
    }
}
