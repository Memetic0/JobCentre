using JobCentre.Shared.Models;

namespace JobCentre.Client.Tests;

public class ModelTests
{
    [Fact]
    public void Job_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var job = new Job
        {
            JobId = "job-123",
            FunctionName = "ProcessOrder",
            Parameters = new Dictionary<string, object> { ["key"] = "value" },
            Status = JobStatus.Pending,
            Priority = JobPriority.High,
            SubmittedAt = DateTime.UtcNow,
            StartedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            AssignedTo = "instance-1",
            Result = new { success = true },
            ErrorMessage = "error",
            RetryCount = 1
        };

        // Assert
        Assert.Equal("job-123", job.JobId);
        Assert.Equal("ProcessOrder", job.FunctionName);
        Assert.Equal(JobStatus.Pending, job.Status);
        Assert.Equal(JobPriority.High, job.Priority);
        Assert.NotNull(job.Parameters);
        Assert.NotNull(job.Result);
    }

    [Fact]
    public void ServiceInstance_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var instance = new ServiceInstance
        {
            ServiceId = "service-1",
            InstanceId = "instance-1",
            ConnectionId = "conn-123",
            Functions = new List<string> { "Func1", "Func2" },
            Status = InstanceStatus.Available,
            CurrentLoad = 3,
            MaxConcurrency = 10,
            LastHeartbeat = DateTime.UtcNow,
            ConnectedAt = DateTime.UtcNow
        };

        // Assert
        Assert.Equal("service-1", instance.ServiceId);
        Assert.Equal("instance-1", instance.InstanceId);
        Assert.Equal(InstanceStatus.Available, instance.Status);
        Assert.Equal(3, instance.CurrentLoad);
        Assert.Equal(10, instance.MaxConcurrency);
        Assert.Equal(2, instance.Functions.Count);
    }

    [Fact]
    public void JobLock_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var jobLock = new JobLock
        {
            JobId = "job-123",
            InstanceId = "instance-1",
            ConnectionId = "conn-123",
            LockedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5)
        };

        // Assert
        Assert.Equal("job-123", jobLock.JobId);
        Assert.Equal("instance-1", jobLock.InstanceId);
        Assert.Equal("conn-123", jobLock.ConnectionId);
        Assert.True(jobLock.ExpiresAt > jobLock.LockedAt);
    }

    [Fact]
    public void Channel_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var channel = new Channel
        {
            ChannelName = "test-channel",
            Persistent = true,
            RetentionPeriod = TimeSpan.FromHours(24),
            CreatedAt = DateTime.UtcNow,
            Subscribers = new List<string> { "sub1", "sub2" },
            MessageCount = 10
        };

        // Assert
        Assert.Equal("test-channel", channel.ChannelName);
        Assert.True(channel.Persistent);
        Assert.Equal(TimeSpan.FromHours(24), channel.RetentionPeriod);
        Assert.Equal(2, channel.Subscribers.Count);
        Assert.Equal(10, channel.MessageCount);
    }

    [Fact]
    public void ChannelMessage_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var message = new ChannelMessage
        {
            MessageId = "msg-123",
            ChannelName = "test-channel",
            Payload = new { data = "test" },
            PublishedAt = DateTime.UtcNow,
            PublisherId = "publisher-1"
        };

        // Assert
        Assert.Equal("msg-123", message.MessageId);
        Assert.Equal("test-channel", message.ChannelName);
        Assert.NotNull(message.Payload);
        Assert.Equal("publisher-1", message.PublisherId);
    }

    [Fact]
    public void FunctionDefinition_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var function = new FunctionDefinition
        {
            Name = "ProcessOrder",
            Description = "Processes customer orders",
            OutputChannel = "orders_completed",
            RequiredParams = new List<Parameter>
            {
                new Parameter { Name = "orderId", Type = "string" }
            },
            OptionalParams = new List<Parameter>
            {
                new Parameter { Name = "priority", Type = "string", DefaultValue = "normal" }
            }
        };

        // Assert
        Assert.Equal("ProcessOrder", function.Name);
        Assert.Equal("orders_completed", function.OutputChannel);
        Assert.Single(function.RequiredParams);
        Assert.Single(function.OptionalParams);
    }

    [Fact]
    public void ServiceRegistration_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var registration = new ServiceRegistration
        {
            ServiceId = "order-service",
            ServiceName = "OrderService",
            Functions = new List<FunctionDefinition>(),
            HealthEndpoint = "http://localhost/health",
            Status = ServiceStatus.Active,
            RegisteredAt = DateTime.UtcNow,
            LastHeartbeat = DateTime.UtcNow
        };

        // Assert
        Assert.Equal("order-service", registration.ServiceId);
        Assert.Equal("OrderService", registration.ServiceName);
        Assert.Equal(ServiceStatus.Active, registration.Status);
        Assert.NotNull(registration.Functions);
    }

    [Fact]
    public void JobSubmissionRequest_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var request = new JobSubmissionRequest
        {
            FunctionName = "ProcessOrder",
            Parameters = new Dictionary<string, object> { ["orderId"] = "123" },
            Priority = JobPriority.High
        };

        // Assert
        Assert.Equal("ProcessOrder", request.FunctionName);
        Assert.Equal(JobPriority.High, request.Priority);
        Assert.NotEmpty(request.Parameters);
    }

    [Fact]
    public void JobSubmissionResponse_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var response = new JobSubmissionResponse
        {
            JobId = "job-123",
            Status = JobStatus.Pending,
            SubmittedAt = DateTime.UtcNow,
            EstimatedCompletionTime = DateTime.UtcNow.AddMinutes(5)
        };

        // Assert
        Assert.Equal("job-123", response.JobId);
        Assert.Equal(JobStatus.Pending, response.Status);
        Assert.True(response.EstimatedCompletionTime > response.SubmittedAt);
    }

    [Fact]
    public void Parameter_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var parameter = new Parameter
        {
            Name = "orderId",
            Type = "string",
            DefaultValue = "default-value"
        };

        // Assert
        Assert.Equal("orderId", parameter.Name);
        Assert.Equal("string", parameter.Type);
        Assert.Equal("default-value", parameter.DefaultValue);
    }

    [Fact]
    public void SystemStatistics_Properties_ShouldGetAndSet()
    {
        // Arrange & Act
        var stats = new SystemStatistics
        {
            Timestamp = DateTime.UtcNow,
            SystemUptime = 3600.5,
            TotalJobsSubmitted = 1500,
            TotalJobsCompleted = 1000,
            TotalJobsFailed = 50,
            PendingJobs = 100,
            ProcessingJobs = 50,
            RegisteredServices = 5,
            ActiveInstances = 10,
            ActiveChannels = 3,
            JobsPerSecond = 10.5,
            AverageJobDuration = 2.5
        };

        // Assert
        Assert.NotEqual(default, stats.Timestamp);
        Assert.Equal(3600.5, stats.SystemUptime);
        Assert.Equal(1500, stats.TotalJobsSubmitted);
        Assert.Equal(1000, stats.TotalJobsCompleted);
        Assert.Equal(50, stats.TotalJobsFailed);
        Assert.Equal(100, stats.PendingJobs);
        Assert.Equal(50, stats.ProcessingJobs);
        Assert.Equal(5, stats.RegisteredServices);
        Assert.Equal(10, stats.ActiveInstances);
        Assert.Equal(3, stats.ActiveChannels);
        Assert.Equal(10.5, stats.JobsPerSecond);
        Assert.Equal(2.5, stats.AverageJobDuration);
    }

    [Fact]
    public void JobStatus_Enum_ShouldHaveExpectedValues()
    {
        // Assert
        Assert.Equal(0, (int)JobStatus.Pending);
        Assert.Equal(1, (int)JobStatus.Processing);
        Assert.Equal(2, (int)JobStatus.Completed);
        Assert.Equal(3, (int)JobStatus.Failed);
        Assert.Equal(4, (int)JobStatus.Cancelled);
    }

    [Fact]
    public void JobPriority_Enum_ShouldHaveExpectedValues()
    {
        // Assert
        Assert.Equal(0, (int)JobPriority.Low);
        Assert.Equal(1, (int)JobPriority.Normal);
        Assert.Equal(2, (int)JobPriority.High);
        Assert.Equal(3, (int)JobPriority.Critical);
    }

    [Fact]
    public void ServiceStatus_Enum_ShouldHaveExpectedValues()
    {
        // Assert
        Assert.Equal(0, (int)ServiceStatus.Active);
        Assert.Equal(1, (int)ServiceStatus.Inactive);
        Assert.Equal(2, (int)ServiceStatus.Unhealthy);
        Assert.Equal(3, (int)ServiceStatus.Deregistered);
    }

    [Fact]
    public void InstanceStatus_Enum_ShouldHaveExpectedValues()
    {
        // Assert
        Assert.Equal(0, (int)InstanceStatus.Available);
        Assert.Equal(1, (int)InstanceStatus.Busy);
        Assert.Equal(2, (int)InstanceStatus.Disconnected);
    }
}
