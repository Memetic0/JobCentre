using Microsoft.AspNetCore.Mvc;
using JobCentre.Hub.Services.Interfaces;
using JobCentre.Shared.Models;

namespace JobCentre.Hub.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StatisticsController : ControllerBase
{
    private readonly IStatusTracker _statusTracker;
    private readonly IRegistryService _registryService;
    private readonly IChannelManager _channelManager;
    private readonly ILogger<StatisticsController> _logger;
    private static readonly DateTime _startTime = DateTime.UtcNow;

    public StatisticsController(
        IStatusTracker statusTracker,
        IRegistryService registryService,
        IChannelManager channelManager,
        ILogger<StatisticsController> logger)
    {
        _statusTracker = statusTracker;
        _registryService = registryService;
        _channelManager = channelManager;
        _logger = logger;
    }

    [HttpGet("system")]
    public async Task<IActionResult> GetSystemStatistics()
    {
        try
        {
            var stats = await _statusTracker.GetStatisticsAsync();
            var services = await _registryService.GetActiveServicesAsync();

            var uptime = (DateTime.UtcNow - _startTime).TotalSeconds;

            // Count channels by checking all unique output channels from services
            var activeChannels = services
                .SelectMany(s => s.Functions.Select(f => f.OutputChannel))
                .Distinct()
                .Count();

            var systemStats = new SystemStatistics
            {
                Timestamp = DateTime.UtcNow,
                TotalJobsSubmitted = stats.TotalJobsSubmitted,
                TotalJobsCompleted = stats.TotalJobsCompleted,
                TotalJobsFailed = stats.TotalJobsFailed,
                PendingJobs = stats.PendingJobs,
                ProcessingJobs = stats.ProcessingJobs,
                RegisteredServices = services.Count(),
                ActiveInstances = services.Count(), // Simplified - could track actual instances
                ActiveChannels = activeChannels,
                JobsPerSecond = stats.JobsPerSecond,
                AverageJobDuration = stats.AverageJobDuration,
                SystemUptime = uptime
            };

            return Ok(systemStats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving system statistics");
            return StatusCode(500, new { error = "Failed to retrieve statistics" });
        }
    }
}
