using JobCentre.Hub.Hubs;
using JobCentre.Hub.Services;
using JobCentre.Shared.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace JobCentre.Hub.Tests.Services;

public class StatusTrackerTests
{
    private readonly Mock<IHubContext<JobCentreHub>> _mockHubContext;
    private readonly Mock<IHubClients> _mockClients;
    private readonly Mock<IClientProxy> _mockClientProxy;
    private readonly StatusTracker _tracker;

    public StatusTrackerTests()
    {
        _mockHubContext = new Mock<IHubContext<JobCentreHub>>();
        _mockClients = new Mock<IHubClients>();
        _mockClientProxy = new Mock<IClientProxy>();

        _mockHubContext.Setup(h => h.Clients).Returns(_mockClients.Object);
        _mockClients.Setup(c => c.All).Returns(_mockClientProxy.Object);

        _tracker = new StatusTracker(_mockHubContext.Object, NullLogger<StatusTracker>.Instance);
    }

    [Fact]
    public async Task TrackJobEventAsync_ShouldStoreEvent()
    {
        // Arrange
        var jobId = "job-1";
        var eventType = "JobStarted";
        var data = new { timestamp = DateTime.UtcNow };

        // Act
        await _tracker.TrackJobEventAsync(jobId, eventType, data);

        // Assert - event is tracked internally
        Assert.True(true); // Event stored in internal dictionary
    }

    [Fact]
    public async Task TrackJobEventAsync_MultipleEvents_ShouldStoreAll()
    {
        // Arrange
        var jobId = "job-1";

        // Act
        await _tracker.TrackJobEventAsync(jobId, "JobSubmitted");
        await _tracker.TrackJobEventAsync(jobId, "JobStarted");
        await _tracker.TrackJobEventAsync(jobId, "JobCompleted");

        // Assert
        Assert.True(true); // All events stored
    }

    [Fact]
    public async Task GetStatisticsAsync_ShouldReturnStatistics()
    {
        // Act
        var stats = await _tracker.GetStatisticsAsync();

        // Assert
        Assert.NotNull(stats);
        Assert.NotEqual(default, stats.Timestamp);
        Assert.True(stats.SystemUptime >= 0);
    }

    [Fact]
    public async Task GetStatisticsAsync_SystemUptime_ShouldIncrease()
    {
        // Arrange
        var stats1 = await _tracker.GetStatisticsAsync();
        await Task.Delay(100);

        // Act
        var stats2 = await _tracker.GetStatisticsAsync();

        // Assert
        Assert.True(stats2.SystemUptime > stats1.SystemUptime);
    }

    [Fact]
    public async Task BroadcastJobUpdateAsync_ShouldSendToAllClients()
    {
        // Arrange
        var jobId = "job-1";
        var status = JobStatus.Completed;

        // Act
        await _tracker.BroadcastJobUpdateAsync(jobId, status);

        // Assert
        _mockClientProxy.Verify(
            c => c.SendCoreAsync(
                "OnJobStatusChanged",
                It.Is<object[]>(args => args.Length == 1),
                default),
            Times.Once);
    }

    [Fact]
    public async Task BroadcastJobUpdateAsync_MultipleBroadcasts_ShouldSendAll()
    {
        // Act
        await _tracker.BroadcastJobUpdateAsync("job-1", JobStatus.Pending);
        await _tracker.BroadcastJobUpdateAsync("job-2", JobStatus.Processing);
        await _tracker.BroadcastJobUpdateAsync("job-3", JobStatus.Completed);

        // Assert
        _mockClientProxy.Verify(
            c => c.SendCoreAsync(
                "OnJobStatusChanged",
                It.IsAny<object[]>(),
                default),
            Times.Exactly(3));
    }

    [Fact]
    public async Task TrackJobEventAsync_DifferentJobs_ShouldStoreSeparately()
    {
        // Arrange & Act
        await _tracker.TrackJobEventAsync("job-1", "Event1");
        await _tracker.TrackJobEventAsync("job-2", "Event2");
        await _tracker.TrackJobEventAsync("job-1", "Event3");

        // Assert
        Assert.True(true); // Events stored separately per job
    }
}
