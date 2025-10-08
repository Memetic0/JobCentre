using JobCentre.Hub.Services;
using JobCentre.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace JobCentre.Hub.Tests.Services;

public class ConnectionManagerTests
{
    private readonly ConnectionManager _manager;

    public ConnectionManagerTests()
    {
        _manager = new ConnectionManager(NullLogger<ConnectionManager>.Instance);
    }

    [Fact]
    public async Task RegisterInstanceAsync_ShouldRegisterInstance()
    {
        // Arrange
        var serviceId = "test-service";
        var instanceId = "instance-1";
        var connectionId = "conn-123";
        var functions = new List<string> { "Function1", "Function2" };

        // Act
        await _manager.RegisterInstanceAsync(serviceId, instanceId, connectionId, functions);

        // Assert
        var instance = await _manager.GetInstanceByConnectionAsync(connectionId);
        Assert.NotNull(instance);
        Assert.Equal(instanceId, instance.InstanceId);
        Assert.Equal(serviceId, instance.ServiceId);
        Assert.Equal(connectionId, instance.ConnectionId);
        Assert.Equal(InstanceStatus.Available, instance.Status);
        Assert.Equal(0, instance.CurrentLoad);
    }

    [Fact]
    public async Task DeregisterInstanceAsync_ShouldRemoveInstance()
    {
        // Arrange
        var connectionId = "conn-123";
        await _manager.RegisterInstanceAsync("service", "instance", connectionId, new List<string>());

        // Act
        await _manager.DeregisterInstanceAsync(connectionId);

        // Assert
        var instance = await _manager.GetInstanceByConnectionAsync(connectionId);
        Assert.Null(instance);
    }

    [Fact]
    public async Task GetInstancesByFunctionAsync_ShouldReturnMatchingInstances()
    {
        // Arrange
        await _manager.RegisterInstanceAsync("service1", "instance1", "conn1", new List<string> { "FunctionA", "FunctionB" });
        await _manager.RegisterInstanceAsync("service2", "instance2", "conn2", new List<string> { "FunctionB", "FunctionC" });
        await _manager.RegisterInstanceAsync("service3", "instance3", "conn3", new List<string> { "FunctionC" });

        // Act
        var instances = await _manager.GetInstancesByFunctionAsync("FunctionB");

        // Assert
        Assert.Equal(2, instances.Count);
        Assert.Contains(instances, i => i.InstanceId == "instance1");
        Assert.Contains(instances, i => i.InstanceId == "instance2");
    }

    [Fact]
    public async Task GetInstancesByFunctionAsync_NoMatches_ShouldReturnEmpty()
    {
        // Arrange
        await _manager.RegisterInstanceAsync("service", "instance", "conn", new List<string> { "Function1" });

        // Act
        var instances = await _manager.GetInstancesByFunctionAsync("NonExistentFunction");

        // Assert
        Assert.Empty(instances);
    }

    [Fact]
    public async Task UpdateInstanceStatusAsync_ShouldUpdateStatus()
    {
        // Arrange
        var instanceId = "instance-1";
        await _manager.RegisterInstanceAsync("service", instanceId, "conn", new List<string>());

        // Act
        await _manager.UpdateInstanceStatusAsync(instanceId, InstanceStatus.Busy);

        // Assert
        var instance = await _manager.GetInstanceByConnectionAsync("conn");
        Assert.Equal(InstanceStatus.Busy, instance!.Status);
    }

    [Fact]
    public async Task IncrementInstanceLoadAsync_ShouldIncreaseLoad()
    {
        // Arrange
        var instanceId = "instance-1";
        await _manager.RegisterInstanceAsync("service", instanceId, "conn", new List<string>());

        // Act
        await _manager.IncrementInstanceLoadAsync(instanceId);
        await _manager.IncrementInstanceLoadAsync(instanceId);

        // Assert
        var instance = await _manager.GetInstanceByConnectionAsync("conn");
        Assert.Equal(2, instance!.CurrentLoad);
    }

    [Fact]
    public async Task IncrementInstanceLoadAsync_ReachingMaxConcurrency_ShouldSetBusy()
    {
        // Arrange
        var instanceId = "instance-1";
        await _manager.RegisterInstanceAsync("service", instanceId, "conn", new List<string>());

        // Act
        for (int i = 0; i < 5; i++)
        {
            await _manager.IncrementInstanceLoadAsync(instanceId);
        }

        // Assert
        var instance = await _manager.GetInstanceByConnectionAsync("conn");
        Assert.Equal(InstanceStatus.Busy, instance!.Status);
    }

    [Fact]
    public async Task DecrementInstanceLoadAsync_ShouldDecreaseLoad()
    {
        // Arrange
        var instanceId = "instance-1";
        await _manager.RegisterInstanceAsync("service", instanceId, "conn", new List<string>());
        await _manager.IncrementInstanceLoadAsync(instanceId);
        await _manager.IncrementInstanceLoadAsync(instanceId);

        // Act
        await _manager.DecrementInstanceLoadAsync(instanceId);

        // Assert
        var instance = await _manager.GetInstanceByConnectionAsync("conn");
        Assert.Equal(1, instance!.CurrentLoad);
    }

    [Fact]
    public async Task DecrementInstanceLoadAsync_BelowZero_ShouldStayAtZero()
    {
        // Arrange
        var instanceId = "instance-1";
        await _manager.RegisterInstanceAsync("service", instanceId, "conn", new List<string>());

        // Act
        await _manager.DecrementInstanceLoadAsync(instanceId);

        // Assert
        var instance = await _manager.GetInstanceByConnectionAsync("conn");
        Assert.Equal(0, instance!.CurrentLoad);
    }

    [Fact]
    public async Task DecrementInstanceLoadAsync_FromBusy_ShouldSetAvailable()
    {
        // Arrange
        var instanceId = "instance-1";
        await _manager.RegisterInstanceAsync("service", instanceId, "conn", new List<string>());
        
        // Fill to capacity
        for (int i = 0; i < 5; i++)
        {
            await _manager.IncrementInstanceLoadAsync(instanceId);
        }

        // Act
        await _manager.DecrementInstanceLoadAsync(instanceId);

        // Assert
        var instance = await _manager.GetInstanceByConnectionAsync("conn");
        Assert.Equal(InstanceStatus.Available, instance!.Status);
    }

    [Fact]
    public async Task IsInstanceAvailableAsync_AvailableInstance_ShouldReturnTrue()
    {
        // Arrange
        var instanceId = "instance-1";
        await _manager.RegisterInstanceAsync("service", instanceId, "conn", new List<string>());

        // Act
        var isAvailable = await _manager.IsInstanceAvailableAsync(instanceId);

        // Assert
        Assert.True(isAvailable);
    }

    [Fact]
    public async Task IsInstanceAvailableAsync_BusyInstance_ShouldReturnFalse()
    {
        // Arrange
        var instanceId = "instance-1";
        await _manager.RegisterInstanceAsync("service", instanceId, "conn", new List<string>());
        
        for (int i = 0; i < 5; i++)
        {
            await _manager.IncrementInstanceLoadAsync(instanceId);
        }

        // Act
        var isAvailable = await _manager.IsInstanceAvailableAsync(instanceId);

        // Assert
        Assert.False(isAvailable);
    }

    [Fact]
    public async Task IsInstanceAvailableAsync_NonExistentInstance_ShouldReturnFalse()
    {
        // Act
        var isAvailable = await _manager.IsInstanceAvailableAsync("non-existent");

        // Assert
        Assert.False(isAvailable);
    }

    [Fact]
    public async Task RegisterInstanceAsync_DuplicateInstance_ShouldOverwrite()
    {
        // Arrange
        var instanceId = "instance-1";
        var connectionId = "conn-123";
        await _manager.RegisterInstanceAsync("service", instanceId, connectionId, new List<string> { "Func1" });

        // Act
        await _manager.RegisterInstanceAsync("service", instanceId, connectionId, new List<string> { "Func2" });

        // Assert
        var instance = await _manager.GetInstanceByConnectionAsync(connectionId);
        Assert.Single(instance!.Functions);
        Assert.Equal("Func2", instance.Functions[0]);
    }
}
