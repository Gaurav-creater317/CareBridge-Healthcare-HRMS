using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CareBridge.PatientService.Controllers;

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
            service = "CareBridge.PatientService",
            status = "Healthy",
            port = 5102,
            timestampUtc = DateTime.UtcNow
        });
    }
}
