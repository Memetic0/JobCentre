using JobCentre.Shared.Models;

namespace JobCentre.Hub.Services.Interfaces;

public interface IRouterEngine
{
    Task<string?> RouteJobAsync(Job job);
    Task<ServiceInstance?> SelectServiceInstanceAsync(string functionName);
    IEnumerable<ServiceInstance> GetAvailableInstances(string functionName);
}
