using JobCentre.Shared.Models;

namespace JobCentre.Hub.Services.Interfaces;

public interface IRegistryService
{
    Task<ServiceRegistration> RegisterServiceAsync(ServiceRegistration registration);
    Task<bool> DeregisterServiceAsync(string serviceId);
    Task<IEnumerable<ServiceRegistration>> GetActiveServicesAsync();
    Task<ServiceRegistration?> GetServiceByIdAsync(string serviceId);
    Task<FunctionDefinition?> GetFunctionDefinitionAsync(string functionName);
    Task UpdateServiceHealthAsync(string serviceId, ServiceStatus status);
}
