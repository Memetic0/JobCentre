using JobCentre.Shared.Models;

namespace JobCentre.Hub.Services.Interfaces;

public interface IStatusTracker
{
    Task TrackJobEventAsync(string jobId, string eventType, object? data = null);
    Task<SystemStatistics> GetStatisticsAsync();
    Task BroadcastJobUpdateAsync(string jobId, JobStatus status);
}
