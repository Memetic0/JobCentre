using System.Collections.Concurrent;
using JobCentre.Shared.Models;
using JobCentre.Hub.Services.Interfaces;

namespace JobCentre.Hub.Services;

public class LockManager : ILockManager
{
    private readonly ConcurrentDictionary<string, JobLock> _locks = new();
    private readonly ILogger<LockManager> _logger;

    public LockManager(ILogger<LockManager> logger)
    {
        _logger = logger;
    }

    public Task<bool> TryAcquireLockAsync(string jobId, string instanceId, string connectionId, TimeSpan? timeout = null)
    {
        var lockTimeout = timeout ?? TimeSpan.FromMinutes(5);
        var jobLock = new JobLock
        {
            JobId = jobId,
            InstanceId = instanceId,
            ConnectionId = connectionId,
            LockedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.Add(lockTimeout)
        };

        var acquired = _locks.TryAdd(jobId, jobLock);

        if (acquired)
        {
            _logger.LogDebug("Lock acquired for job {JobId} by instance {InstanceId}", jobId, instanceId);
            
            // Schedule automatic release on expiration
            _ = Task.Delay(lockTimeout).ContinueWith(async _ =>
            {
                if (_locks.TryGetValue(jobId, out var currentLock) && 
                    currentLock.ExpiresAt <= DateTime.UtcNow)
                {
                    await ReleaseLockAsync(jobId);
                    _logger.LogWarning("Lock expired and released for job {JobId}", jobId);
                }
            });
        }
        else
        {
            _logger.LogWarning("Failed to acquire lock for job {JobId} - already locked", jobId);
        }

        return Task.FromResult(acquired);
    }

    public Task ReleaseLockAsync(string jobId)
    {
        if (_locks.TryRemove(jobId, out var jobLock))
        {
            _logger.LogDebug("Lock released for job {JobId}", jobId);
        }

        return Task.CompletedTask;
    }

    public Task<JobLock?> GetLockAsync(string jobId)
    {
        _locks.TryGetValue(jobId, out var jobLock);
        return Task.FromResult(jobLock);
    }

    public Task<List<string>> GetJobsByConnectionAsync(string connectionId)
    {
        var jobIds = _locks.Values
            .Where(l => l.ConnectionId == connectionId)
            .Select(l => l.JobId)
            .ToList();

        return Task.FromResult(jobIds);
    }

    public Task ExtendLockTimeoutAsync(string jobId, TimeSpan extension)
    {
        if (_locks.TryGetValue(jobId, out var jobLock))
        {
            jobLock.ExpiresAt = DateTime.UtcNow.Add(extension);
            _logger.LogDebug("Lock timeout extended for job {JobId}", jobId);
        }

        return Task.CompletedTask;
    }

    public Task CleanupExpiredLocksAsync()
    {
        var now = DateTime.UtcNow;
        var expiredLocks = _locks
            .Where(kvp => kvp.Value.ExpiresAt <= now)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var jobId in expiredLocks)
        {
            _locks.TryRemove(jobId, out _);
            _logger.LogWarning("Expired lock cleaned up for job {JobId}", jobId);
        }

        return Task.CompletedTask;
    }
}
