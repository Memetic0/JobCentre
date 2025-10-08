namespace JobCentre.Shared.Interfaces;

/// <summary>
/// Load balancing strategy for distributing jobs across instances
/// </summary>
public interface ILoadBalancer
{
    /// <summary>
    /// Selects an instance from the available instances
    /// </summary>
    Models.ServiceInstance SelectInstance(List<Models.ServiceInstance> instances);
}

/// <summary>
/// Least connections load balancing strategy
/// </summary>
public class LeastConnectionsBalancer : ILoadBalancer
{
    public Models.ServiceInstance SelectInstance(List<Models.ServiceInstance> instances)
    {
        if (instances == null || instances.Count == 0)
            throw new ArgumentException("No instances available", nameof(instances));

        return instances
            .Where(i => i.Status == Models.InstanceStatus.Available)
            .OrderBy(i => i.CurrentLoad)
            .First();
    }
}

/// <summary>
/// Round-robin load balancing strategy
/// </summary>
public class RoundRobinBalancer : ILoadBalancer
{
    private int _currentIndex = 0;

    public Models.ServiceInstance SelectInstance(List<Models.ServiceInstance> instances)
    {
        if (instances == null || instances.Count == 0)
            throw new ArgumentException("No instances available", nameof(instances));

        var availableInstances = instances
            .Where(i => i.Status == Models.InstanceStatus.Available)
            .ToList();

        if (availableInstances.Count == 0)
            throw new InvalidOperationException("No available instances");

        var index = Interlocked.Increment(ref _currentIndex) - 1;
        return availableInstances[index % availableInstances.Count];
    }
}

/// <summary>
/// Random load balancing strategy
/// </summary>
public class RandomBalancer : ILoadBalancer
{
    public Models.ServiceInstance SelectInstance(List<Models.ServiceInstance> instances)
    {
        if (instances == null || instances.Count == 0)
            throw new ArgumentException("No instances available", nameof(instances));

        var availableInstances = instances
            .Where(i => i.Status == Models.InstanceStatus.Available)
            .ToList();

        if (availableInstances.Count == 0)
            throw new InvalidOperationException("No available instances");

        return availableInstances[Random.Shared.Next(availableInstances.Count)];
    }
}
