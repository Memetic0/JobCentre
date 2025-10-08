using System.Collections.Concurrent;
using JobCentre.Hub.Hubs;
using JobCentre.Shared.Models;
using Microsoft.AspNetCore.SignalR;
using JobCentre.Hub.Services.Interfaces;

namespace JobCentre.Hub.Services;

public class StatusTracker : IStatusTracker
{
    private readonly ConcurrentDictionary<string, List<JobEvent>> _jobEvents = new();
    private readonly IHubContext<JobCentreHub> _hubContext;
    private readonly ILogger<StatusTracker> _logger;
    private DateTime _startTime = DateTime.UtcNow;

    public StatusTracker(
        IHubContext<JobCentreHub> hubContext,
        ILogger<StatusTracker> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public Task TrackJobEventAsync(string jobId, string eventType, object? data = null)
    {
        var jobEvent = new JobEvent
        {
            JobId = jobId,
            EventType = eventType,
            Timestamp = DateTime.UtcNow,
            Data = data
        };

        _jobEvents.AddOrUpdate(
            jobId,
            _ => new List<JobEvent> { jobEvent },
            (_, events) =>
            {
                events.Add(jobEvent);
                return events;
            });

        _logger.LogDebug("Job event tracked: {JobId} - {EventType}", jobId, eventType);

        return Task.CompletedTask;
    }

    public Task<SystemStatistics> GetStatisticsAsync()
    {
        var stats = new SystemStatistics
        {
            Timestamp = DateTime.UtcNow,
            SystemUptime = (DateTime.UtcNow - _startTime).TotalSeconds
        };

        return Task.FromResult(stats);
    }

    public async Task BroadcastJobUpdateAsync(string jobId, JobStatus status)
    {
        await _hubContext.Clients.All.SendAsync("OnJobStatusChanged", new
        {
            jobId,
            status = status.ToString(),
            timestamp = DateTime.UtcNow
        });
    }
}

public class JobEvent
{
    public string JobId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public object? Data { get; set; }
}
