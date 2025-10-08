using System.Collections.Concurrent;
using JobCentre.Shared.Models;
using JobCentre.Hub.Services.Interfaces;

namespace JobCentre.Hub.Services;

public class RegistryService : IRegistryService
{
    private readonly ConcurrentDictionary<string, ServiceRegistration> _services = new();
    private readonly ConcurrentDictionary<string, FunctionDefinition> _functions = new();
    private readonly ILogger<RegistryService> _logger;

    public RegistryService(ILogger<RegistryService> logger)
    {
        _logger = logger;
    }

    public Task<ServiceRegistration> RegisterServiceAsync(ServiceRegistration registration)
    {
        registration.RegisteredAt = DateTime.UtcNow;
        registration.Status = ServiceStatus.Active;
        registration.LastHeartbeat = DateTime.UtcNow;

        _services.AddOrUpdate(registration.ServiceId, registration, (_, _) => registration);

        // Index functions
        foreach (var function in registration.Functions)
        {
            _functions.AddOrUpdate(function.Name, function, (_, _) => function);
        }

        _logger.LogInformation("Service registered: {ServiceId} with {FunctionCount} functions",
            registration.ServiceId, registration.Functions.Count);

        return Task.FromResult(registration);
    }

    public Task<bool> DeregisterServiceAsync(string serviceId)
    {
        if (_services.TryRemove(serviceId, out var service))
        {
            // Remove function mappings
            foreach (var function in service.Functions)
            {
                _functions.TryRemove(function.Name, out _);
            }

            _logger.LogInformation("Service deregistered: {ServiceId}", serviceId);
            return Task.FromResult(true);
        }

        return Task.FromResult(false);
    }

    public Task<IEnumerable<ServiceRegistration>> GetActiveServicesAsync()
    {
        var activeServices = _services.Values
            .Where(s => s.Status == ServiceStatus.Active)
            .ToList();

        return Task.FromResult<IEnumerable<ServiceRegistration>>(activeServices);
    }

    public Task<ServiceRegistration?> GetServiceByIdAsync(string serviceId)
    {
        _services.TryGetValue(serviceId, out var service);
        return Task.FromResult(service);
    }

    public Task<FunctionDefinition?> GetFunctionDefinitionAsync(string functionName)
    {
        _functions.TryGetValue(functionName, out var function);
        return Task.FromResult(function);
    }

    public Task UpdateServiceHealthAsync(string serviceId, ServiceStatus status)
    {
        if (_services.TryGetValue(serviceId, out var service))
        {
            service.Status = status;
            service.LastHeartbeat = DateTime.UtcNow;
        }

        return Task.CompletedTask;
    }
}
