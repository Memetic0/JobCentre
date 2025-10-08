using JobCentre.Hub.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace JobCentre.Hub.Tests.Services;

public class LockManagerTests
{
    private readonly LockManager _manager;

    public LockManagerTests()
    {
        _manager = new LockManager(NullLogger<LockManager>.Instance);
    }

    [Fact]
    public async Task TryAcquireLockAsync_FirstAttempt_ShouldSucceed()
    {
        // Arrange
        var jobId = "job-1";
        var instanceId = "instance-1";
        var connectionId = "conn-1";

        // Act
        var acquired = await _manager.TryAcquireLockAsync(jobId, instanceId, connectionId);

        // Assert
        Assert.True(acquired);
    }

    [Fact]
    public async Task TryAcquireLockAsync_DuplicateAttempt_ShouldFail()
    {
        // Arrange
        var jobId = "job-1";
        await _manager.TryAcquireLockAsync(jobId, "instance-1", "conn-1");

        // Act
        var acquired = await _manager.TryAcquireLockAsync(jobId, "instance-2", "conn-2");

        // Assert
        Assert.False(acquired);
    }

    [Fact]
    public async Task GetLockAsync_ExistingLock_ShouldReturnLock()
    {
        // Arrange
        var jobId = "job-1";
        var instanceId = "instance-1";
        var connectionId = "conn-1";
        await _manager.TryAcquireLockAsync(jobId, instanceId, connectionId);

        // Act
        var jobLock = await _manager.GetLockAsync(jobId);

        // Assert
        Assert.NotNull(jobLock);
        Assert.Equal(jobId, jobLock.JobId);
        Assert.Equal(instanceId, jobLock.InstanceId);
        Assert.Equal(connectionId, jobLock.ConnectionId);
    }

    [Fact]
    public async Task GetLockAsync_NonExistentLock_ShouldReturnNull()
    {
        // Act
        var jobLock = await _manager.GetLockAsync("non-existent");

        // Assert
        Assert.Null(jobLock);
    }

    [Fact]
    public async Task ReleaseLockAsync_ShouldRemoveLock()
    {
        // Arrange
        var jobId = "job-1";
        await _manager.TryAcquireLockAsync(jobId, "instance-1", "conn-1");

        // Act
        await _manager.ReleaseLockAsync(jobId);

        // Assert
        var jobLock = await _manager.GetLockAsync(jobId);
        Assert.Null(jobLock);
    }

    [Fact]
    public async Task ReleaseLockAsync_AllowsReacquire()
    {
        // Arrange
        var jobId = "job-1";
        await _manager.TryAcquireLockAsync(jobId, "instance-1", "conn-1");
        await _manager.ReleaseLockAsync(jobId);

        // Act
        var acquired = await _manager.TryAcquireLockAsync(jobId, "instance-2", "conn-2");

        // Assert
        Assert.True(acquired);
    }

    [Fact]
    public async Task GetJobsByConnectionAsync_ShouldReturnMatchingJobs()
    {
        // Arrange
        var connectionId = "conn-1";
        await _manager.TryAcquireLockAsync("job-1", "instance-1", connectionId);
        await _manager.TryAcquireLockAsync("job-2", "instance-1", connectionId);
        await _manager.TryAcquireLockAsync("job-3", "instance-2", "conn-2");

        // Act
        var jobs = await _manager.GetJobsByConnectionAsync(connectionId);

        // Assert
        Assert.Equal(2, jobs.Count);
        Assert.Contains("job-1", jobs);
        Assert.Contains("job-2", jobs);
    }

    [Fact]
    public async Task GetJobsByConnectionAsync_NoMatches_ShouldReturnEmpty()
    {
        // Arrange
        await _manager.TryAcquireLockAsync("job-1", "instance-1", "conn-1");

        // Act
        var jobs = await _manager.GetJobsByConnectionAsync("conn-2");

        // Assert
        Assert.Empty(jobs);
    }

    [Fact]
    public async Task ExtendLockTimeoutAsync_ShouldUpdateExpiration()
    {
        // Arrange
        var jobId = "job-1";
        await _manager.TryAcquireLockAsync(jobId, "instance-1", "conn-1", TimeSpan.FromMinutes(5));
        var originalLock = await _manager.GetLockAsync(jobId);
        var originalExpiration = originalLock!.ExpiresAt;

        // Act
        await Task.Delay(100); // Small delay to ensure time difference
        await _manager.ExtendLockTimeoutAsync(jobId, TimeSpan.FromMinutes(10));

        // Assert
        var extendedLock = await _manager.GetLockAsync(jobId);
        Assert.True(extendedLock!.ExpiresAt > originalExpiration);
    }

    [Fact]
    public async Task ExtendLockTimeoutAsync_NonExistentLock_ShouldNotThrow()
    {
        // Act & Assert (should not throw)
        await _manager.ExtendLockTimeoutAsync("non-existent", TimeSpan.FromMinutes(10));
    }

    [Fact]
    public async Task CleanupExpiredLocksAsync_ShouldRemoveExpiredLocks()
    {
        // Arrange
        await _manager.TryAcquireLockAsync("job-1", "instance-1", "conn-1", TimeSpan.FromMilliseconds(100));
        await _manager.TryAcquireLockAsync("job-2", "instance-2", "conn-2", TimeSpan.FromHours(1));
        
        await Task.Delay(200); // Wait for first lock to expire

        // Act
        await _manager.CleanupExpiredLocksAsync();

        // Assert
        var lock1 = await _manager.GetLockAsync("job-1");
        var lock2 = await _manager.GetLockAsync("job-2");
        
        Assert.Null(lock1); // Should be cleaned up
        Assert.NotNull(lock2); // Should still exist
    }

    [Fact]
    public async Task TryAcquireLockAsync_WithCustomTimeout_ShouldSetCorrectExpiration()
    {
        // Arrange
        var jobId = "job-1";
        var timeout = TimeSpan.FromMinutes(10);
        var beforeAcquire = DateTime.UtcNow;

        // Act
        await _manager.TryAcquireLockAsync(jobId, "instance-1", "conn-1", timeout);

        // Assert
        var jobLock = await _manager.GetLockAsync(jobId);
        var expectedExpiration = beforeAcquire.Add(timeout);
        
        Assert.NotNull(jobLock);
        Assert.True(jobLock.ExpiresAt >= expectedExpiration);
        Assert.True(jobLock.ExpiresAt <= expectedExpiration.AddSeconds(5)); // Allow 5 second tolerance
    }

    [Fact]
    public async Task TryAcquireLockAsync_AutoExpiration_ShouldReleaseLock()
    {
        // Arrange
        var jobId = "job-1";
        await _manager.TryAcquireLockAsync(jobId, "instance-1", "conn-1", TimeSpan.FromMilliseconds(100));

        // Act
        await Task.Delay(200); // Wait for auto-expiration

        // Assert
        var jobLock = await _manager.GetLockAsync(jobId);
        Assert.Null(jobLock);
    }
}
