using System.Net.Http.Json;
using JobCentre.Shared.Models;

namespace ExampleGateway.Services;

/// <summary>
/// Service for submitting jobs to JobCentre hub
/// </summary>
public class JobSubmissionService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<JobSubmissionService> _logger;

    public JobSubmissionService(
        IHttpClientFactory httpClientFactory,
        ILogger<JobSubmissionService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<JobSubmissionResponse> SubmitJobAsync(JobSubmissionRequest request)
    {
        var client = _httpClientFactory.CreateClient("JobCentreHub");

        _logger.LogInformation("Submitting job for function: {FunctionName}", request.FunctionName);

        var response = await client.PostAsJsonAsync("/api/jobs/submit", request);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JobSubmissionResponse>();
        
        _logger.LogInformation("Job submitted: {JobId}", result?.JobId);

        return result!;
    }

    public async Task<Job?> GetJobStatusAsync(string jobId)
    {
        var client = _httpClientFactory.CreateClient("JobCentreHub");

        _logger.LogInformation("Getting status for job: {JobId}", jobId);

        try
        {
            var response = await client.GetAsync($"/api/jobs/{jobId}");
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<Job>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting job status for {JobId}", jobId);
            throw;
        }
    }
}
