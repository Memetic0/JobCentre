using System.Net.Http.Json;
using JobCentre.Shared.Models;
using Microsoft.Extensions.Logging;

namespace JobCentre.Gateway;

/// <summary>
/// JobCentre gateway client for submitting jobs and retrieving job status
/// </summary>
public class JobCentreGateway
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<JobCentreGateway>? _logger;
    private readonly string _clientName;

    public JobCentreGateway(
        IHttpClientFactory httpClientFactory,
        ILogger<JobCentreGateway>? logger = null,
        string clientName = "JobCentreHub")
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _logger = logger;
        _clientName = clientName;
    }

    /// <summary>
    /// Submits a job to the JobCentre hub
    /// </summary>
    public async Task<JobSubmissionResponse> SubmitJobAsync(JobSubmissionRequest request)
    {
        var client = _httpClientFactory.CreateClient(_clientName);

        _logger?.LogInformation("Submitting job for function: {FunctionName}", request.FunctionName);

        var response = await client.PostAsJsonAsync("/api/jobs/submit", request);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<JobSubmissionResponse>();

        _logger?.LogInformation("Job submitted: {JobId}", result?.JobId);

        return result!;
    }

    /// <summary>
    /// Gets the status of a job by ID
    /// </summary>
    public async Task<Job?> GetJobStatusAsync(string jobId)
    {
        var client = _httpClientFactory.CreateClient(_clientName);

        _logger?.LogInformation("Getting status for job: {JobId}", jobId);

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
            _logger?.LogError(ex, "Error getting job status for {JobId}", jobId);
            throw;
        }
    }

    /// <summary>
    /// Gets job history from the hub
    /// </summary>
    public async Task<List<Job>> GetJobHistoryAsync()
    {
        var client = _httpClientFactory.CreateClient(_clientName);

        _logger?.LogInformation("Getting job history");

        try
        {
            var response = await client.GetAsync("/api/jobs/history");
            response.EnsureSuccessStatusCode();

            var jobs = await response.Content.ReadFromJsonAsync<List<Job>>();
            return jobs ?? new List<Job>();
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error getting job history");
            throw;
        }
    }
}
