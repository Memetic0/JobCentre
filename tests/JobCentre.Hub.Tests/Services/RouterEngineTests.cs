using JobCentre.Hub.Services;
using JobCentre.Hub.Services.Interfaces;
using JobCentre.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace JobCentre.Hub.Tests.Services;

public class RouterEngineTests
{
    private readonly Mock<IConnectionManager> _mockConnectionManager;
    private readonly RouterEngine _engine;

    public RouterEngineTests()
    {
        _mockConnectionManager = new Mock<IConnectionManager>();
        _engine = new RouterEngine(_mockConnectionManager.Object, NullLogger<RouterEngine>.Instance);
    }

    [Fact]
    public async Task RouteJobAsync_WithAvailableInstance_ShouldReturnInstanceId()
    {
        // Arrange
        var job = new Job
        {
            JobId = "job-1",
            FunctionName = "TestFunction"
        };

        var instance = new ServiceInstance
        {
            InstanceId = "instance-1",
            Status = InstanceStatus.Available,
            CurrentLoad = 0,
            MaxConcurrency = 5,
            Functions = new List<string> { "TestFunction" }
        };

        _mockConnectionManager
            .Setup(m => m.GetInstancesByFunctionAsync("TestFunction"))
            .ReturnsAsync(new List<ServiceInstance> { instance });

        // Act
        var result = await _engine.RouteJobAsync(job);

        // Assert
        Assert.Equal("instance-1", result);
        Assert.Equal("instance-1", job.AssignedTo);
    }

    [Fact]
    public async Task RouteJobAsync_NoAvailableInstances_ShouldReturnNull()
    {
        // Arrange
        var job = new Job
        {
            JobId = "job-1",
            FunctionName = "TestFunction"
        };

        _mockConnectionManager
            .Setup(m => m.GetInstancesByFunctionAsync("TestFunction"))
            .ReturnsAsync(new List<ServiceInstance>());

        // Act
        var result = await _engine.RouteJobAsync(job);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task RouteJobAsync_OnlyBusyInstances_ShouldReturnNull()
    {
        // Arrange
        var job = new Job
        {
            JobId = "job-1",
            FunctionName = "TestFunction"
        };

        var instance = new ServiceInstance
        {
            InstanceId = "instance-1",
            Status = InstanceStatus.Busy,
            CurrentLoad = 5,
            MaxConcurrency = 5,
            Functions = new List<string> { "TestFunction" }
        };

        _mockConnectionManager
            .Setup(m => m.GetInstancesByFunctionAsync("TestFunction"))
            .ReturnsAsync(new List<ServiceInstance> { instance });

        // Act
        var result = await _engine.RouteJobAsync(job);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task SelectServiceInstanceAsync_MultipleInstances_ShouldSelectLeastLoaded()
    {
        // Arrange
        var instances = new List<ServiceInstance>
        {
            new ServiceInstance
            {
                InstanceId = "instance-1",
                Status = InstanceStatus.Available,
                CurrentLoad = 3,
                MaxConcurrency = 5,
                Functions = new List<string> { "TestFunction" }
            },
            new ServiceInstance
            {
                InstanceId = "instance-2",
                Status = InstanceStatus.Available,
                CurrentLoad = 1,
                MaxConcurrency = 5,
                Functions = new List<string> { "TestFunction" }
            },
            new ServiceInstance
            {
                InstanceId = "instance-3",
                Status = InstanceStatus.Available,
                CurrentLoad = 2,
                MaxConcurrency = 5,
                Functions = new List<string> { "TestFunction" }
            }
        };

        _mockConnectionManager
            .Setup(m => m.GetInstancesByFunctionAsync("TestFunction"))
            .ReturnsAsync(instances);

        // Act
        var result = await _engine.SelectServiceInstanceAsync("TestFunction");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("instance-2", result.InstanceId); // Should select instance with load = 1
    }

    [Fact]
    public async Task SelectServiceInstanceAsync_InstanceAtMaxCapacity_ShouldExclude()
    {
        // Arrange
        var instances = new List<ServiceInstance>
        {
            new ServiceInstance
            {
                InstanceId = "instance-1",
                Status = InstanceStatus.Available,
                CurrentLoad = 5,
                MaxConcurrency = 5,
                Functions = new List<string> { "TestFunction" }
            },
            new ServiceInstance
            {
                InstanceId = "instance-2",
                Status = InstanceStatus.Available,
                CurrentLoad = 2,
                MaxConcurrency = 5,
                Functions = new List<string> { "TestFunction" }
            }
        };

        _mockConnectionManager
            .Setup(m => m.GetInstancesByFunctionAsync("TestFunction"))
            .ReturnsAsync(instances);

        // Act
        var result = await _engine.SelectServiceInstanceAsync("TestFunction");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("instance-2", result.InstanceId); // Should exclude instance-1 (at capacity)
    }

    [Fact]
    public async Task SelectServiceInstanceAsync_NoAvailableInstances_ShouldReturnNull()
    {
        // Arrange
        _mockConnectionManager
            .Setup(m => m.GetInstancesByFunctionAsync("TestFunction"))
            .ReturnsAsync(new List<ServiceInstance>());

        // Act
        var result = await _engine.SelectServiceInstanceAsync("TestFunction");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GetAvailableInstances_ShouldReturnOnlyAvailableInstances()
    {
        // Arrange
        var instances = new List<ServiceInstance>
        {
            new ServiceInstance
            {
                InstanceId = "instance-1",
                Status = InstanceStatus.Available,
                Functions = new List<string> { "TestFunction" }
            },
            new ServiceInstance
            {
                InstanceId = "instance-2",
                Status = InstanceStatus.Busy,
                Functions = new List<string> { "TestFunction" }
            },
            new ServiceInstance
            {
                InstanceId = "instance-3",
                Status = InstanceStatus.Available,
                Functions = new List<string> { "TestFunction" }
            }
        };

        _mockConnectionManager
            .Setup(m => m.GetInstancesByFunctionAsync("TestFunction"))
            .ReturnsAsync(instances);

        // Act
        var result = _engine.GetAvailableInstances("TestFunction");

        // Assert
        Assert.Equal(2, result.Count());
        Assert.Contains(result, i => i.InstanceId == "instance-1");
        Assert.Contains(result, i => i.InstanceId == "instance-3");
    }
}
