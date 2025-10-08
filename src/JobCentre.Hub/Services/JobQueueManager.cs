using System.Collections.Concurrent;
using JobCentre.Shared.Models;
using JobCentre.Hub.Services.Interfaces;

namespace JobCentre.Hub.Services;

public class JobQueueManager : IJobQueueManager
{
    private readonly ConcurrentDictionary<string, Job> _jobs = new();
    private readonly ConcurrentDictionary<string, ConcurrentQueue<Job>> _queuesByFunction = new();
    private readonly ILogger<JobQueueManager> _logger;
    private JobDispatcherService? _dispatcher;

    public JobQueueManager(ILogger<JobQueueManager> logger)
    {
        _logger = logger;
    }

    public void SetDispatcher(JobDispatcherService dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public Task<JobSubmissionResponse> SubmitJobAsync(JobSubmissionRequest request)
    {
        var job = new Job
        {
            JobId = Guid.NewGuid().ToString("N"),
            FunctionName = request.FunctionName,
            Parameters = request.Parameters,
            Priority = request.Priority,
            Status = JobStatus.Pending,
            SubmittedAt = DateTime.UtcNow
        };

        _jobs.TryAdd(job.JobId, job);

        // Add to function-specific queue
        var queue = _queuesByFunction.GetOrAdd(request.FunctionName, _ => new ConcurrentQueue<Job>());
        queue.Enqueue(job);

        var response = new JobSubmissionResponse
        {
            JobId = job.JobId,
            Status = job.Status,
            SubmittedAt = job.SubmittedAt,
            EstimatedCompletionTime = DateTime.UtcNow.AddMinutes(5)
        };

        _logger.LogInformation("Job submitted: {JobId} for function {FunctionName}", job.JobId, job.FunctionName);

        // Notify dispatcher about new job
        _dispatcher?.NotifyJobSubmitted(request.FunctionName);

        return Task.FromResult(response);
    }

    public Task<Job?> GetNextJobAsync(string functionName)
    {
        if (_queuesByFunction.TryGetValue(functionName, out var queue))
        {
            // Keep trying to dequeue until we find a pending job or queue is empty
            while (queue.TryDequeue(out var job))
            {
                // Only return jobs that are still pending
                if (job.Status == JobStatus.Pending)
                {
                    return Task.FromResult<Job?>(job);
                }
                // Skip jobs that are already processing or completed
                _logger.LogDebug("Skipping job {JobId} with status {Status}", job.JobId, job.Status);
            }
        }

        return Task.FromResult<Job?>(null);
    }

    public Task UpdateJobStatusAsync(string jobId, JobStatus status)
    {
        if (_jobs.TryGetValue(jobId, out var job))
        {
            job.Status = status;
            
            if (status == JobStatus.Processing && job.StartedAt == null)
            {
                job.StartedAt = DateTime.UtcNow;
            }
        }

        return Task.CompletedTask;
    }

    public Task<Job?> GetJobByIdAsync(string jobId)
    {
        _jobs.TryGetValue(jobId, out var job);
        return Task.FromResult(job);
    }

    public Task CompleteJobAsync(string jobId, object result)
    {
        if (_jobs.TryGetValue(jobId, out var job))
        {
            job.Status = JobStatus.Completed;
            job.CompletedAt = DateTime.UtcNow;
            job.Result = result;
            
            _logger.LogInformation("Job completed: {JobId}", jobId);
        }

        return Task.CompletedTask;
    }

    public Task FailJobAsync(string jobId, string errorMessage)
    {
        if (_jobs.TryGetValue(jobId, out var job))
        {
            job.Status = JobStatus.Failed;
            job.CompletedAt = DateTime.UtcNow;
            job.ErrorMessage = errorMessage;
            job.RetryCount++;
            
            _logger.LogError("Job failed: {JobId}, Error: {Error}", jobId, errorMessage);
        }

        return Task.CompletedTask;
    }

    public Task RequeueJobAsync(string jobId)
    {
        if (_jobs.TryGetValue(jobId, out var job))
        {
            job.Status = JobStatus.Pending;
            job.AssignedTo = null;
            
            var queue = _queuesByFunction.GetOrAdd(job.FunctionName, _ => new ConcurrentQueue<Job>());
            queue.Enqueue(job);
            
            _logger.LogWarning("Job requeued: {JobId}", jobId);
        }

        return Task.CompletedTask;
    }

    public Task<IEnumerable<Job>> GetJobHistoryAsync()
    {
        var jobs = _jobs.Values.OrderByDescending(j => j.SubmittedAt).ToList();
        return Task.FromResult<IEnumerable<Job>>(jobs);
    }
}
