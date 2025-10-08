using JobCentre.Shared.Interfaces;
using JobCentre.Shared.Models;
using JobCentre.Hub.Services.Interfaces;

namespace JobCentre.Hub.Services;

public class RouterEngine : IRouterEngine
{
    private readonly IConnectionManager _connectionManager;
    private readonly ILoadBalancer _loadBalancer;
    private readonly ILogger<RouterEngine> _logger;

    public RouterEngine(
        IConnectionManager connectionManager,
        ILogger<RouterEngine> logger)
    {
        _connectionManager = connectionManager;
        _loadBalancer = new LeastConnectionsBalancer(); // Default strategy
        _logger = logger;
    }

    public async Task<string?> RouteJobAsync(Job job)
    {
        var instance = await SelectServiceInstanceAsync(job.FunctionName);
        
        if (instance == null)
        {
            _logger.LogWarning("No available instances for function: {FunctionName}", job.FunctionName);
            return null;
        }

        job.AssignedTo = instance.InstanceId;
        return instance.InstanceId;
    }

    public async Task<ServiceInstance?> SelectServiceInstanceAsync(string functionName)
    {
        var instances = await _connectionManager.GetInstancesByFunctionAsync(functionName);
        var availableInstances = instances
            .Where(i => i.Status == InstanceStatus.Available)
            .Where(i => i.CurrentLoad < i.MaxConcurrency)
            .ToList();

        if (!availableInstances.Any())
        {
            return null;
        }

        return _loadBalancer.SelectInstance(availableInstances);
    }

    public IEnumerable<ServiceInstance> GetAvailableInstances(string functionName)
    {
        var instances = _connectionManager.GetInstancesByFunctionAsync(functionName).Result;
        return instances.Where(i => i.Status == InstanceStatus.Available);
    }
}
