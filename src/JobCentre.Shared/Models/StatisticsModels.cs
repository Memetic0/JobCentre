namespace JobCentre.Shared.Models;

/// <summary>
/// System-wide statistics
/// </summary>
public class SystemStatistics
{
    public DateTime Timestamp { get; set; }
    
    public int TotalJobsSubmitted { get; set; }
    
    public int TotalJobsCompleted { get; set; }
    
    public int TotalJobsFailed { get; set; }
    
    public int PendingJobs { get; set; }
    
    public int ProcessingJobs { get; set; }
    
    public int RegisteredServices { get; set; }
    
    public int ActiveInstances { get; set; }
    
    public int ActiveChannels { get; set; }
    
    public double JobsPerSecond { get; set; }
    
    public double AverageJobDuration { get; set; }
    
    public double SystemUptime { get; set; }
}

/// <summary>
/// Job-specific statistics
/// </summary>
public class JobStatistics
{
    public string FunctionName { get; set; } = string.Empty;
    
    public int TotalExecutions { get; set; }
    
    public int SuccessCount { get; set; }
    
    public int FailureCount { get; set; }
    
    public double SuccessRate { get; set; }
    
    public double AverageDuration { get; set; }
    
    public double MinDuration { get; set; }
    
    public double MaxDuration { get; set; }
}

/// <summary>
/// Channel activity statistics
/// </summary>
public class ChannelStatistics
{
    public string ChannelName { get; set; } = string.Empty;
    
    public int TotalMessages { get; set; }
    
    public int SubscriberCount { get; set; }
    
    public double MessagesPerSecond { get; set; }
    
    public DateTime LastMessageAt { get; set; }
}
