namespace JobCentre.Shared.Exceptions;

/// <summary>
/// Base exception for JobCentre operations
/// </summary>
public class JobCentreException : Exception
{
    public string ErrorCode { get; set; }

    public JobCentreException(string message, string errorCode) : base(message)
    {
        ErrorCode = errorCode;
    }

    public JobCentreException(string message, string errorCode, Exception innerException) 
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}

/// <summary>
/// Thrown when a service is not found
/// </summary>
public class ServiceNotFoundException : JobCentreException
{
    public ServiceNotFoundException(string serviceId) 
        : base($"Service not found: {serviceId}", Constants.ErrorCodes.ServiceNotFound)
    {
    }
}

/// <summary>
/// Thrown when a function is not found
/// </summary>
public class FunctionNotFoundException : JobCentreException
{
    public FunctionNotFoundException(string functionName) 
        : base($"Function not found: {functionName}", Constants.ErrorCodes.FunctionNotFound)
    {
    }
}

/// <summary>
/// Thrown when job parameters are invalid
/// </summary>
public class InvalidParametersException : JobCentreException
{
    public InvalidParametersException(string message) 
        : base(message, Constants.ErrorCodes.InvalidParameters)
    {
    }
}

/// <summary>
/// Thrown when a job is not found
/// </summary>
public class JobNotFoundException : JobCentreException
{
    public JobNotFoundException(string jobId) 
        : base($"Job not found: {jobId}", Constants.ErrorCodes.JobNotFound)
    {
    }
}

/// <summary>
/// Thrown when connection to hub fails
/// </summary>
public class ConnectionFailedException : JobCentreException
{
    public ConnectionFailedException(string message, Exception? innerException = null) 
        : base(message, Constants.ErrorCodes.ConnectionFailed, innerException!)
    {
    }
}

/// <summary>
/// Thrown when a job times out
/// </summary>
public class JobTimeoutException : JobCentreException
{
    public JobTimeoutException(string jobId) 
        : base($"Job timed out: {jobId}", Constants.ErrorCodes.TimeoutExceeded)
    {
    }
}
