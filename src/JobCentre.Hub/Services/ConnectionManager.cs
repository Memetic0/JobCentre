using System.Collections.Concurrent;
using JobCentre.Shared.Models;
using JobCentre.Hub.Services.Interfaces;

namespace JobCentre.Hub.Services;

public class ConnectionManager : IConnectionManager
{
    private readonly ConcurrentDictionary<string, ServiceInstance> _instances = new();
    private readonly ConcurrentDictionary<string, string> _connectionToInstance = new();
    private readonly ILogger<ConnectionManager> _logger;

    public ConnectionManager(ILogger<ConnectionManager> logger)
    {
        _logger = logger;
    }

    public Task RegisterInstanceAsync(string serviceId, string instanceId, string connectionId, List<string> functions)
    {
        var instance = new ServiceInstance
        {
            ServiceId = serviceId,
            InstanceId = instanceId,
            ConnectionId = connectionId,
            Functions = functions,
            Status = InstanceStatus.Available,
            CurrentLoad = 0,
            LastHeartbeat = DateTime.UtcNow,
            ConnectedAt = DateTime.UtcNow,
            MaxConcurrency = 5
        };

        _instances.AddOrUpdate(instanceId, instance, (_, _) => instance);
        _connectionToInstance.AddOrUpdate(connectionId, instanceId, (_, _) => instanceId);

        _logger.LogInformation(
            "Instance registered: {InstanceId} ({ServiceId}) on connection {ConnectionId}",
            instanceId, serviceId, connectionId);

        return Task.CompletedTask;
    }

    public Task DeregisterInstanceAsync(string connectionId)
    {
        if (_connectionToInstance.TryRemove(connectionId, out var instanceId))
        {
            _instances.TryRemove(instanceId, out _);
            _logger.LogInformation("Instance deregistered: {InstanceId}", instanceId);
        }

        return Task.CompletedTask;
    }

    public Task<List<ServiceInstance>> GetInstancesByFunctionAsync(string functionName)
    {
        var instances = _instances.Values
            .Where(i => i.Functions.Contains(functionName))
            .ToList();

        return Task.FromResult(instances);
    }

    public Task<ServiceInstance?> GetInstanceByConnectionAsync(string connectionId)
    {
        if (_connectionToInstance.TryGetValue(connectionId, out var instanceId))
        {
            _instances.TryGetValue(instanceId, out var instance);
            return Task.FromResult(instance);
        }

        return Task.FromResult<ServiceInstance?>(null);
    }

    public Task UpdateInstanceStatusAsync(string instanceId, InstanceStatus status)
    {
        if (_instances.TryGetValue(instanceId, out var instance))
        {
            instance.Status = status;
            instance.LastHeartbeat = DateTime.UtcNow;
        }

        return Task.CompletedTask;
    }

    public Task IncrementInstanceLoadAsync(string instanceId)
    {
        if (_instances.TryGetValue(instanceId, out var instance))
        {
            instance.CurrentLoad++;
            
            // Update status based on load
            if (instance.CurrentLoad >= instance.MaxConcurrency)
            {
                instance.Status = InstanceStatus.Busy;
            }
        }

        return Task.CompletedTask;
    }

    public Task DecrementInstanceLoadAsync(string instanceId)
    {
        if (_instances.TryGetValue(instanceId, out var instance))
        {
            instance.CurrentLoad = Math.Max(0, instance.CurrentLoad - 1);
            
            // Update status if no longer busy
            if (instance.CurrentLoad < instance.MaxConcurrency && instance.Status == InstanceStatus.Busy)
            {
                instance.Status = InstanceStatus.Available;
            }
        }

        return Task.CompletedTask;
    }

    public Task<bool> IsInstanceAvailableAsync(string instanceId)
    {
        if (_instances.TryGetValue(instanceId, out var instance))
        {
            return Task.FromResult(
                instance.Status == InstanceStatus.Available && 
                instance.CurrentLoad < instance.MaxConcurrency);
        }

        return Task.FromResult(false);
    }
}
