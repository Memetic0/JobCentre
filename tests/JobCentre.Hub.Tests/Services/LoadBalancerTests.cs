using JobCentre.Shared.Interfaces;
using JobCentre.Shared.Models;

namespace JobCentre.Hub.Tests.Services;

public class LoadBalancerTests
{
    private List<ServiceInstance> CreateTestInstances()
    {
        return new List<ServiceInstance>
        {
            new ServiceInstance
            {
                InstanceId = "instance-1",
                Status = InstanceStatus.Available,
                CurrentLoad = 0,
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
            },
            new ServiceInstance
            {
                InstanceId = "instance-3",
                Status = InstanceStatus.Available,
                CurrentLoad = 1,
                MaxConcurrency = 5,
                Functions = new List<string> { "TestFunction" }
            }
        };
    }

    [Fact]
    public void LeastConnectionsBalancer_ShouldSelectLeastLoadedInstance()
    {
        // Arrange
        var balancer = new LeastConnectionsBalancer();
        var instances = CreateTestInstances();

        // Act
        var selected = balancer.SelectInstance(instances);

        // Assert
        Assert.Equal("instance-1", selected.InstanceId); // Load = 0
    }

    [Fact]
    public void LeastConnectionsBalancer_EmptyList_ShouldThrowException()
    {
        // Arrange
        var balancer = new LeastConnectionsBalancer();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => balancer.SelectInstance(new List<ServiceInstance>()));
    }

    [Fact]
    public void LeastConnectionsBalancer_NullList_ShouldThrowException()
    {
        // Arrange
        var balancer = new LeastConnectionsBalancer();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => balancer.SelectInstance(null!));
    }

    [Fact]
    public void LeastConnectionsBalancer_NoAvailableInstances_ShouldThrowException()
    {
        // Arrange
        var balancer = new LeastConnectionsBalancer();
        var instances = new List<ServiceInstance>
        {
            new ServiceInstance
            {
                InstanceId = "instance-1",
                Status = InstanceStatus.Busy,
                CurrentLoad = 5,
                MaxConcurrency = 5
            }
        };

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => balancer.SelectInstance(instances));
    }

    [Fact]
    public void RoundRobinBalancer_ShouldDistributeEvenly()
    {
        // Arrange
        var balancer = new RoundRobinBalancer();
        var instances = CreateTestInstances();

        // Act
        var selected1 = balancer.SelectInstance(instances);
        var selected2 = balancer.SelectInstance(instances);
        var selected3 = balancer.SelectInstance(instances);
        var selected4 = balancer.SelectInstance(instances);

        // Assert
        Assert.NotEqual(selected1.InstanceId, selected2.InstanceId);
        Assert.NotEqual(selected2.InstanceId, selected3.InstanceId);
        Assert.Equal(selected1.InstanceId, selected4.InstanceId); // Should wrap around
    }

    [Fact]
    public void RoundRobinBalancer_SingleInstance_ShouldReturnSameInstance()
    {
        // Arrange
        var balancer = new RoundRobinBalancer();
        var instances = new List<ServiceInstance>
        {
            new ServiceInstance
            {
                InstanceId = "instance-1",
                Status = InstanceStatus.Available,
                CurrentLoad = 0,
                MaxConcurrency = 5
            }
        };

        // Act
        var selected1 = balancer.SelectInstance(instances);
        var selected2 = balancer.SelectInstance(instances);

        // Assert
        Assert.Equal(selected1.InstanceId, selected2.InstanceId);
    }

    [Fact]
    public void RoundRobinBalancer_EmptyList_ShouldThrowException()
    {
        // Arrange
        var balancer = new RoundRobinBalancer();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => balancer.SelectInstance(new List<ServiceInstance>()));
    }

    [Fact]
    public void RoundRobinBalancer_NoAvailableInstances_ShouldThrowException()
    {
        // Arrange
        var balancer = new RoundRobinBalancer();
        var instances = new List<ServiceInstance>
        {
            new ServiceInstance
            {
                InstanceId = "instance-1",
                Status = InstanceStatus.Busy,
                CurrentLoad = 5,
                MaxConcurrency = 5
            }
        };

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => balancer.SelectInstance(instances));
    }

    [Fact]
    public void RandomBalancer_ShouldSelectFromAvailableInstances()
    {
        // Arrange
        var balancer = new RandomBalancer();
        var instances = CreateTestInstances();

        // Act
        var selected = balancer.SelectInstance(instances);

        // Assert
        Assert.Contains(instances, i => i.InstanceId == selected.InstanceId);
        Assert.Equal(InstanceStatus.Available, selected.Status);
    }

    [Fact]
    public void RandomBalancer_MultipleSelections_ShouldVary()
    {
        // Arrange
        var balancer = new RandomBalancer();
        var instances = CreateTestInstances();
        var selections = new HashSet<string>();

        // Act
        for (int i = 0; i < 20; i++)
        {
            var selected = balancer.SelectInstance(instances);
            selections.Add(selected.InstanceId);
        }

        // Assert
        Assert.True(selections.Count > 1); // Should select different instances
    }

    [Fact]
    public void RandomBalancer_EmptyList_ShouldThrowException()
    {
        // Arrange
        var balancer = new RandomBalancer();

        // Act & Assert
        Assert.Throws<ArgumentException>(() => balancer.SelectInstance(new List<ServiceInstance>()));
    }

    [Fact]
    public void RandomBalancer_NoAvailableInstances_ShouldThrowException()
    {
        // Arrange
        var balancer = new RandomBalancer();
        var instances = new List<ServiceInstance>
        {
            new ServiceInstance
            {
                InstanceId = "instance-1",
                Status = InstanceStatus.Busy,
                CurrentLoad = 5,
                MaxConcurrency = 5
            }
        };

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => balancer.SelectInstance(instances));
    }

    [Fact]
    public void RoundRobinBalancer_ThreadSafe_ShouldHandleConcurrentAccess()
    {
        // Arrange
        var balancer = new RoundRobinBalancer();
        var instances = CreateTestInstances();
        var selections = new System.Collections.Concurrent.ConcurrentBag<ServiceInstance>();

        // Act
        Parallel.For(0, 100, _ =>
        {
            var selected = balancer.SelectInstance(instances);
            selections.Add(selected);
        });

        // Assert
        Assert.Equal(100, selections.Count);
        Assert.True(selections.All(s => instances.Any(i => i.InstanceId == s.InstanceId)));
    }
}
