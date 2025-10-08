namespace JobCentre.Shared.Configuration;

/// <summary>
/// Configuration options for JobCentre clients
/// </summary>
public class JobCentreOptions
{
    /// <summary>
    /// URL of the JobCentre hub
    /// </summary>
    public string HubUrl { get; set; } = "https://localhost:5000";

    /// <summary>
    /// Unique identifier for this service
    /// </summary>
    public string ServiceId { get; set; } = string.Empty;

    /// <summary>
    /// Display name for this service
    /// </summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>
    /// Maximum number of concurrent jobs this instance can handle
    /// </summary>
    public int MaxConcurrency { get; set; } = 5;

    /// <summary>
    /// Enable automatic reconnection on disconnect
    /// </summary>
    public bool AutoReconnect { get; set; } = true;

    /// <summary>
    /// Maximum number of reconnection attempts
    /// </summary>
    public int MaxRetries { get; set; } = 5;

    /// <summary>
    /// Delay between reconnection attempts
    /// </summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Health check endpoint for this service
    /// </summary>
    public string? HealthEndpoint { get; set; }

    /// <summary>
    /// Interval for sending heartbeats
    /// </summary>
    public TimeSpan HeartbeatInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Timeout for job execution
    /// </summary>
    public TimeSpan JobTimeout { get; set; } = TimeSpan.FromMinutes(5);
}

/// <summary>
/// Configuration options for JobCentre hub
/// </summary>
public class JobCentreHubOptions
{
    /// <summary>
    /// Maximum number of times a job can be retried
    /// </summary>
    public int MaxJobRetries { get; set; } = 3;

    /// <summary>
    /// Default timeout for job locks (in seconds)
    /// </summary>
    public int JobLockTimeout { get; set; } = 300;

    /// <summary>
    /// Interval for health checks (in seconds)
    /// </summary>
    public int HealthCheckInterval { get; set; } = 30;

    /// <summary>
    /// Default retention period for channel messages
    /// </summary>
    public TimeSpan DefaultChannelRetention { get; set; } = TimeSpan.FromHours(24);

    /// <summary>
    /// Load balancing strategy
    /// </summary>
    public string LoadBalancingStrategy { get; set; } = "LeastConnections";

    /// <summary>
    /// Enable job persistence
    /// </summary>
    public bool EnableJobPersistence { get; set; } = false;

    /// <summary>
    /// Connection string for persistence (if enabled)
    /// </summary>
    public string? PersistenceConnectionString { get; set; }
}
