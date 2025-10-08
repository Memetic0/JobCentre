using System.ComponentModel.DataAnnotations;

namespace JobCentre.Shared.Models;

/// <summary>
/// Represents a job in the JobCentre system
/// </summary>
public class Job
{
    public string JobId { get; set; } = string.Empty;
    
    [Required]
    public string FunctionName { get; set; } = string.Empty;
    
    public Dictionary<string, object> Parameters { get; set; } = new();
    
    public JobStatus Status { get; set; }
    
    public JobPriority Priority { get; set; }
    
    public DateTime SubmittedAt { get; set; }
    
    public DateTime? StartedAt { get; set; }
    
    public DateTime? CompletedAt { get; set; }
    
    public string? AssignedTo { get; set; }
    
    public object? Result { get; set; }
    
    public string? ErrorMessage { get; set; }
    
    public int RetryCount { get; set; }
}

/// <summary>
/// Job execution status
/// </summary>
public enum JobStatus
{
    Pending,
    Processing,
    Completed,
    Failed,
    Cancelled
}

/// <summary>
/// Job priority levels
/// </summary>
public enum JobPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Critical = 3
}

/// <summary>
/// Request to submit a new job
/// </summary>
public class JobSubmissionRequest
{
    [Required]
    public string FunctionName { get; set; } = string.Empty;
    
    [Required]
    public Dictionary<string, object> Parameters { get; set; } = new();
    
    public JobPriority Priority { get; set; } = JobPriority.Normal;
}

/// <summary>
/// Response after job submission
/// </summary>
public class JobSubmissionResponse
{
    public string JobId { get; set; } = string.Empty;
    
    public JobStatus Status { get; set; }
    
    public DateTime SubmittedAt { get; set; }
    
    public DateTime? EstimatedCompletionTime { get; set; }
}

/// <summary>
/// Notification sent to workers when a job is assigned
/// </summary>
public class JobNotification
{
    public string JobId { get; set; } = string.Empty;
    
    public string FunctionName { get; set; } = string.Empty;
    
    public Dictionary<string, object> Parameters { get; set; } = new();
    
    public DateTime AssignedAt { get; set; }
    
    public int TimeoutSeconds { get; set; } = 300;
}

/// <summary>
/// Query filter for job history
/// </summary>
public class JobQueryFilter
{
    public JobStatus? Status { get; set; }
    
    public string? FunctionName { get; set; }
    
    public DateTime? FromDate { get; set; }
    
    public DateTime? ToDate { get; set; }
    
    public int Skip { get; set; } = 0;
    
    public int Take { get; set; } = 50;
}
