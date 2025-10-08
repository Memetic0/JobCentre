using JobCentre.Hub.Services;
using JobCentre.Hub.Services.Interfaces;
using JobCentre.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace JobCentre.Hub.Tests.Services;

public class JobQueueManagerTests
{
    [Fact]
    public async Task SubmitJobAsync_ShouldCreateJobWithUniqueId()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);
        var request = new JobSubmissionRequest
        {
            FunctionName = "TestFunction",
            Parameters = new Dictionary<string, object> { ["test"] = "value" },
            Priority = JobPriority.Normal
        };

        // Act
        var response = await manager.SubmitJobAsync(request);

        // Assert
        Assert.NotNull(response);
        Assert.NotEmpty(response.JobId);
        Assert.Equal(JobStatus.Pending, response.Status);
    }

    [Fact]
    public async Task GetNextJobAsync_ShouldReturnJobFromQueue()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);
        var request = new JobSubmissionRequest
        {
            FunctionName = "TestFunction",
            Parameters = new(),
            Priority = JobPriority.Normal
        };
        await manager.SubmitJobAsync(request);

        // Act
        var job = await manager.GetNextJobAsync("TestFunction");

        // Assert
        Assert.NotNull(job);
        Assert.Equal("TestFunction", job.FunctionName);
    }

    [Fact]
    public async Task CompleteJobAsync_ShouldUpdateJobStatus()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);
        var request = new JobSubmissionRequest
        {
            FunctionName = "TestFunction",
            Parameters = new(),
            Priority = JobPriority.Normal
        };
        var response = await manager.SubmitJobAsync(request);

        // Act
        await manager.CompleteJobAsync(response.JobId, new { success = true });
        var job = await manager.GetJobByIdAsync(response.JobId);

        // Assert
        Assert.NotNull(job);
        Assert.Equal(JobStatus.Completed, job.Status);
        Assert.NotNull(job.CompletedAt);
    }

    [Fact]
    public async Task GetNextJobAsync_EmptyQueue_ShouldReturnNull()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);

        // Act
        var job = await manager.GetNextJobAsync("NonExistentFunction");

        // Assert
        Assert.Null(job);
    }

    [Fact]
    public async Task GetJobByIdAsync_NonExistentJob_ShouldReturnNull()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);

        // Act
        var job = await manager.GetJobByIdAsync("non-existent");

        // Assert
        Assert.Null(job);
    }

    [Fact]
    public async Task FailJobAsync_ShouldUpdateJobStatusAndIncrementRetry()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);
        var request = new JobSubmissionRequest
        {
            FunctionName = "TestFunction",
            Parameters = new(),
            Priority = JobPriority.Normal
        };
        var response = await manager.SubmitJobAsync(request);

        // Act
        await manager.FailJobAsync(response.JobId, "Test error");
        var job = await manager.GetJobByIdAsync(response.JobId);

        // Assert
        Assert.NotNull(job);
        Assert.Equal(JobStatus.Failed, job.Status);
        Assert.Equal("Test error", job.ErrorMessage);
        Assert.Equal(1, job.RetryCount);
        Assert.NotNull(job.CompletedAt);
    }

    [Fact]
    public async Task UpdateJobStatusAsync_ShouldUpdateStatus()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);
        var request = new JobSubmissionRequest
        {
            FunctionName = "TestFunction",
            Parameters = new(),
            Priority = JobPriority.Normal
        };
        var response = await manager.SubmitJobAsync(request);

        // Act
        await manager.UpdateJobStatusAsync(response.JobId, JobStatus.Processing);
        var job = await manager.GetJobByIdAsync(response.JobId);

        // Assert
        Assert.NotNull(job);
        Assert.Equal(JobStatus.Processing, job.Status);
        Assert.NotNull(job.StartedAt);
    }

    [Fact]
    public async Task RequeueJobAsync_ShouldResetJobAndAddBackToQueue()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);
        var request = new JobSubmissionRequest
        {
            FunctionName = "TestFunction",
            Parameters = new(),
            Priority = JobPriority.Normal
        };
        var response = await manager.SubmitJobAsync(request);
        var originalJob = await manager.GetNextJobAsync("TestFunction");
        originalJob!.AssignedTo = "instance-1";

        // Act
        await manager.RequeueJobAsync(response.JobId);
        var requeuedJob = await manager.GetJobByIdAsync(response.JobId);

        // Assert
        Assert.NotNull(requeuedJob);
        Assert.Equal(JobStatus.Pending, requeuedJob.Status);
        Assert.Null(requeuedJob.AssignedTo);
    }

    [Fact]
    public async Task GetJobHistoryAsync_ShouldReturnAllJobs()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);
        await manager.SubmitJobAsync(new JobSubmissionRequest { FunctionName = "Func1", Parameters = new(), Priority = JobPriority.Normal });
        await manager.SubmitJobAsync(new JobSubmissionRequest { FunctionName = "Func2", Parameters = new(), Priority = JobPriority.Normal });
        await manager.SubmitJobAsync(new JobSubmissionRequest { FunctionName = "Func3", Parameters = new(), Priority = JobPriority.Normal });

        // Act
        var history = await manager.GetJobHistoryAsync();

        // Assert
        Assert.Equal(3, history.Count());
    }

    [Fact]
    public async Task GetJobHistoryAsync_ShouldOrderBySubmittedAtDescending()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);
        var response1 = await manager.SubmitJobAsync(new JobSubmissionRequest { FunctionName = "Func1", Parameters = new(), Priority = JobPriority.Normal });
        await Task.Delay(10);
        var response2 = await manager.SubmitJobAsync(new JobSubmissionRequest { FunctionName = "Func2", Parameters = new(), Priority = JobPriority.Normal });
        await Task.Delay(10);
        var response3 = await manager.SubmitJobAsync(new JobSubmissionRequest { FunctionName = "Func3", Parameters = new(), Priority = JobPriority.Normal });

        // Act
        var history = await manager.GetJobHistoryAsync();
        var historyList = history.ToList();

        // Assert
        Assert.Equal(response3.JobId, historyList[0].JobId);
        Assert.Equal(response2.JobId, historyList[1].JobId);
        Assert.Equal(response1.JobId, historyList[2].JobId);
    }

    [Fact]
    public async Task SubmitJobAsync_ShouldSetSubmittedTimestamp()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);
        var beforeSubmit = DateTime.UtcNow;

        // Act
        var response = await manager.SubmitJobAsync(new JobSubmissionRequest 
        { 
            FunctionName = "TestFunction", 
            Parameters = new(), 
            Priority = JobPriority.Normal 
        });

        // Assert
        Assert.True(response.SubmittedAt >= beforeSubmit);
        Assert.True(response.SubmittedAt <= DateTime.UtcNow);
    }

    [Fact]
    public async Task CompleteJobAsync_ShouldStoreResult()
    {
        // Arrange
        var manager = new JobQueueManager(NullLogger<JobQueueManager>.Instance);
        var request = new JobSubmissionRequest
        {
            FunctionName = "TestFunction",
            Parameters = new(),
            Priority = JobPriority.Normal
        };
        var response = await manager.SubmitJobAsync(request);
        var result = new { orderId = "ORD-123", success = true };

        // Act
        await manager.CompleteJobAsync(response.JobId, result);
        var job = await manager.GetJobByIdAsync(response.JobId);

        // Assert
        Assert.NotNull(job!.Result);
    }
}
