using JobCentre.Shared.Models;

namespace JobCentre.Hub.Services.Interfaces;

public interface IJobQueueManager
{
    Task<JobSubmissionResponse> SubmitJobAsync(JobSubmissionRequest request);
    Task<Job?> GetNextJobAsync(string functionName);
    Task UpdateJobStatusAsync(string jobId, JobStatus status);
    Task<Job?> GetJobByIdAsync(string jobId);
    Task CompleteJobAsync(string jobId, object result);
    Task FailJobAsync(string jobId, string errorMessage);
    Task RequeueJobAsync(string jobId);
    Task<IEnumerable<Job>> GetJobHistoryAsync();
}
