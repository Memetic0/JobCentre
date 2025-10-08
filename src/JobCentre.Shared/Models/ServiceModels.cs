using System.ComponentModel.DataAnnotations;

namespace JobCentre.Shared.Models;

/// <summary>
/// Represents a service registration with the JobCentre hub
/// </summary>
public class ServiceRegistration
{
    [Required]
    public string ServiceId { get; set; } = string.Empty;
    
    [Required]
    public string ServiceName { get; set; } = string.Empty;
    
    public List<FunctionDefinition> Functions { get; set; } = new();
    
    public string? HealthEndpoint { get; set; }
    
    public ServiceStatus Status { get; set; }
    
    public DateTime RegisteredAt { get; set; }
    
    public DateTime? LastHeartbeat { get; set; }
}

/// <summary>
/// Defines a function that can be executed by a service
/// </summary>
public class FunctionDefinition
{
    [Required]
    public string Name { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    
    [Required]
    public string OutputChannel { get; set; } = string.Empty;
    
    public List<Parameter> RequiredParams { get; set; } = new();
    
    public List<Parameter> OptionalParams { get; set; } = new();
}

/// <summary>
/// Represents a parameter for a function
/// </summary>
public class Parameter
{
    [Required]
    public string Name { get; set; } = string.Empty;
    
    [Required]
    public string Type { get; set; } = string.Empty;
    
    public string? DefaultValue { get; set; }
    
    public string? Description { get; set; }
}

/// <summary>
/// Service health status
/// </summary>
public enum ServiceStatus
{
    Active,
    Inactive,
    Unhealthy,
    Deregistered
}
