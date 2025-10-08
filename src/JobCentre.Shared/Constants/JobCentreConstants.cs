namespace JobCentre.Shared.Constants;

/// <summary>
/// SignalR hub method names
/// </summary>
public static class HubMethods
{
    // Client -> Server methods
    public const string RegisterService = "RegisterService";
    public const string AcknowledgeJob = "AcknowledgeJob";
    public const string CompleteJob = "CompleteJob";
    public const string FailJob = "FailJob";
    public const string SubscribeToChannel = "SubscribeToChannel";
    public const string UnsubscribeFromChannel = "UnsubscribeFromChannel";
    public const string Heartbeat = "Heartbeat";
    
    // Server -> Client methods
    public const string OnJobAssigned = "OnJobAssigned";
    public const string OnJobCancelled = "OnJobCancelled";
    public const string OnChannelMessage = "OnChannelMessage";
    public const string OnServiceRegistered = "OnServiceRegistered";
    public const string OnServiceDeregistered = "OnServiceDeregistered";
    public const string JobRejected = "JobRejected";
}

/// <summary>
/// Default channel names
/// </summary>
public static class DefaultChannels
{
    public const string Results = "results";
    public const string Errors = "errors";
    public const string Notifications = "notifications";
    public const string System = "system";
}

/// <summary>
/// Configuration keys
/// </summary>
public static class ConfigKeys
{
    public const string HubUrl = "JobCentre:HubUrl";
    public const string ServiceId = "JobCentre:ServiceId";
    public const string ServiceName = "JobCentre:ServiceName";
    public const string MaxConcurrency = "JobCentre:MaxConcurrency";
    public const string HealthCheckInterval = "JobCentre:HealthCheckInterval";
    public const string JobLockTimeout = "JobCentre:JobLockTimeout";
    public const string MaxJobRetries = "JobCentre:MaxJobRetries";
    public const string DefaultChannelRetention = "JobCentre:DefaultChannelRetention";
}

/// <summary>
/// Error codes
/// </summary>
public static class ErrorCodes
{
    public const string ServiceNotFound = "SERVICE_NOT_FOUND";
    public const string FunctionNotFound = "FUNCTION_NOT_FOUND";
    public const string InvalidParameters = "INVALID_PARAMETERS";
    public const string JobNotFound = "JOB_NOT_FOUND";
    public const string ChannelNotFound = "CHANNEL_NOT_FOUND";
    public const string ConnectionFailed = "CONNECTION_FAILED";
    public const string TimeoutExceeded = "TIMEOUT_EXCEEDED";
    public const string DuplicateService = "DUPLICATE_SERVICE";
}
