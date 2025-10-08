using JobCentre.Shared.Models;

namespace JobCentre.Hub.Services.Interfaces;

public interface ILockManager
{
    Task<bool> TryAcquireLockAsync(string jobId, string instanceId, string connectionId, TimeSpan? timeout = null);
    Task ReleaseLockAsync(string jobId);
    Task<JobLock?> GetLockAsync(string jobId);
    Task<List<string>> GetJobsByConnectionAsync(string connectionId);
    Task ExtendLockTimeoutAsync(string jobId, TimeSpan extension);
    Task CleanupExpiredLocksAsync();
}
