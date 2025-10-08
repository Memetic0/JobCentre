using JobCentre.Shared.Models;

namespace JobCentre.Hub.Services.Interfaces;

public interface IConnectionManager
{
    Task RegisterInstanceAsync(string serviceId, string instanceId, string connectionId, List<string> functions);
    Task DeregisterInstanceAsync(string connectionId);
    Task<List<ServiceInstance>> GetInstancesByFunctionAsync(string functionName);
    Task<ServiceInstance?> GetInstanceByConnectionAsync(string connectionId);
    Task UpdateInstanceStatusAsync(string instanceId, InstanceStatus status);
    Task IncrementInstanceLoadAsync(string instanceId);
    Task DecrementInstanceLoadAsync(string instanceId);
    Task<bool> IsInstanceAvailableAsync(string instanceId);
}
