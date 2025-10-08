namespace JobCentre.Shared.Models;

/// <summary>
/// Represents a single instance of a service
/// </summary>
public class ServiceInstance
{
    public string ServiceId { get; set; } = string.Empty;
    
    public string InstanceId { get; set; } = string.Empty;
    
    public string ConnectionId { get; set; } = string.Empty;
    
    public List<string> Functions { get; set; } = new();
    
    public InstanceStatus Status { get; set; }
    
    public int CurrentLoad { get; set; }
    
    public DateTime LastHeartbeat { get; set; }
    
    public int MaxConcurrency { get; set; } = 5;
    
    public DateTime ConnectedAt { get; set; }
}

/// <summary>
/// Instance availability status
/// </summary>
public enum InstanceStatus
{
    Available,
    Busy,
    Disconnected,
    Unhealthy
}

/// <summary>
/// Lock on a job to prevent duplicate processing
/// </summary>
public class JobLock
{
    public string JobId { get; set; } = string.Empty;
    
    public string InstanceId { get; set; } = string.Empty;
    
    public string ConnectionId { get; set; } = string.Empty;
    
    public DateTime LockedAt { get; set; }
    
    public DateTime ExpiresAt { get; set; }
}

/// <summary>
/// Statistics about service instances
/// </summary>
public class InstanceStatistics
{
    public int TotalInstances { get; set; }
    
    public int AvailableInstances { get; set; }
    
    public int BusyInstances { get; set; }
    
    public int DisconnectedInstances { get; set; }
    
    public int TotalActiveJobs { get; set; }
    
    public double AverageLoad { get; set; }
}
