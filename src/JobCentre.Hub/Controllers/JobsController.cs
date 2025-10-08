using Microsoft.AspNetCore.Mvc;
using JobCentre.Hub.Services.Interfaces;
using JobCentre.Shared.Models;

namespace JobCentre.Hub.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JobsController : ControllerBase
{
    private readonly IJobQueueManager _jobQueueManager;
    private readonly IStatusTracker _statusTracker;
    private readonly ILogger<JobsController> _logger;

    public JobsController(
        IJobQueueManager jobQueueManager,
        IStatusTracker statusTracker,
        ILogger<JobsController> logger)
    {
        _jobQueueManager = jobQueueManager;
        _statusTracker = statusTracker;
        _logger = logger;
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] int limit = 100)
    {
        try
        {
            var jobs = await _jobQueueManager.GetJobHistoryAsync();
            return Ok(jobs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving job history");
            return StatusCode(500, new { error = "Failed to retrieve job history" });
        }
    }

    [HttpGet("{jobId}")]
    public async Task<IActionResult> GetById(string jobId)
    {
        try
        {
            var job = await _jobQueueManager.GetJobByIdAsync(jobId);
            if (job == null)
            {
                return NotFound(new { error = $"Job {jobId} not found" });
            }
            return Ok(job);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving job {JobId}", jobId);
            return StatusCode(500, new { error = "Failed to retrieve job" });
        }
    }

    [HttpPost("submit")]
    public async Task<IActionResult> Submit([FromBody] JobSubmissionRequest request)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.FunctionName))
            {
                return BadRequest(new { error = "FunctionName is required" });
            }

            var response = await _jobQueueManager.SubmitJobAsync(request);

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting job");
            return StatusCode(500, new { error = "Failed to submit job" });
        }
    }
}
