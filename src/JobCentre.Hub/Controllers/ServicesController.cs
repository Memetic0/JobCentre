using Microsoft.AspNetCore.Mvc;
using JobCentre.Hub.Services.Interfaces;

namespace JobCentre.Hub.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ServicesController : ControllerBase
{
    private readonly IRegistryService _registryService;
    private readonly ILogger<ServicesController> _logger;

    public ServicesController(IRegistryService registryService, ILogger<ServicesController> logger)
    {
        _registryService = registryService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var services = await _registryService.GetActiveServicesAsync();
            return Ok(new { services });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving services");
            return StatusCode(500, new { error = "Failed to retrieve services" });
        }
    }

    [HttpGet("{serviceId}")]
    public async Task<IActionResult> GetById(string serviceId)
    {
        try
        {
            var service = await _registryService.GetServiceByIdAsync(serviceId);
            if (service == null)
            {
                return NotFound(new { error = $"Service {serviceId} not found" });
            }
            return Ok(service);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving service {ServiceId}", serviceId);
            return StatusCode(500, new { error = "Failed to retrieve service" });
        }
    }
}
