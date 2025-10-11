using JobCentre.Shared.Configuration;
using JobCentre.Shared.Constants;
using JobCentre.Shared.Models;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Logging;

namespace JobCentre.Client;

/// <summary>
/// JobCentre worker client for processing jobs
/// </summary>
public class JobCentreWorker : IAsyncDisposable
{
    private readonly JobCentreOptions _options;
    private readonly ILogger<JobCentreWorker>? _logger;
    private readonly Dictionary<string, Func<Dictionary<string, object>, Task<object>>> _functionHandlers = new();
    private readonly Dictionary<string, FunctionDefinition> _functions = new();
    private readonly Dictionary<string, Action<object>> _channelSubscriptions = new();
    private HubConnection? _hubConnection;
    private string? _instanceId;
    private bool _isRunning;

    public JobCentreWorker(JobCentreOptions options, ILogger<JobCentreWorker>? logger = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _logger = logger;
    }

    /// <summary>
    /// Approach 2: Registers a function using magic strings (existing approach)
    /// Use when you don't have shared libraries and prefer simple string-based API
    /// </summary>
    public void RegisterFunction(
        string functionName,
        Func<Dictionary<string, object>, Task<object>> handler,
        string outputChannel,
        string[]? requiredParams = null,
        string[]? optionalParams = null)
    {
        var function = new FunctionDefinition
        {
            Name = functionName,
            OutputChannel = outputChannel,
            RequiredParams = requiredParams?.Select(p => new Parameter { Name = p, Type = "object" }).ToList() ?? [],
            OptionalParams = optionalParams?.Select(p => new Parameter { Name = p, Type = "object" }).ToList() ?? []
        };

        _functions[functionName] = function;
        _functionHandlers[functionName] = handler;

        _logger?.LogInformation("Registered function: {FunctionName}", functionName);
    }

    /// <summary>
    /// Subscribes to a channel for receiving messages
    /// </summary>
    public void SubscribeToChannel(string channelName, Action<object> handler)
    {
        _channelSubscriptions[channelName] = handler;
        _logger?.LogInformation("Subscribed to channel: {ChannelName}", channelName);
    }

    /// <summary>
    /// Starts the worker and connects to the hub
    /// </summary>
    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_isRunning)
        {
            _logger?.LogWarning("Worker is already running");
            return;
        }

        _logger?.LogInformation("Starting JobCentre worker: {ServiceId}", _options.ServiceId);

        // Build SignalR connection
        _hubConnection = new HubConnectionBuilder()
            .WithUrl(_options.HubUrl)
            .WithAutomaticReconnect()
            .Build();

        // Register client-side handlers
        RegisterHubHandlers();

        // Connect to hub
        await ConnectAsync(cancellationToken);

        // Register service with hub
        await RegisterServiceAsync();

        // Subscribe to channels
        foreach (var channelName in _channelSubscriptions.Keys)
        {
            await _hubConnection.InvokeAsync(HubMethods.SubscribeToChannel, channelName, cancellationToken);
        }

        _isRunning = true;
        _logger?.LogInformation("Worker started successfully with instance ID: {InstanceId}", _instanceId);
    }

    /// <summary>
    /// Stops the worker and disconnects from the hub
    /// </summary>
    public async Task StopAsync()
    {
        if (!_isRunning)
        {
            return;
        }

        _logger?.LogInformation("Stopping JobCentre worker");

        _isRunning = false;

        if (_hubConnection != null)
        {
            await _hubConnection.StopAsync();
        }

        _logger?.LogInformation("Worker stopped");
    }

    private async Task ConnectAsync(CancellationToken cancellationToken)
    {
        var retryCount = 0;

        while (retryCount < _options.MaxRetries)
        {
            try
            {
                await _hubConnection!.StartAsync(cancellationToken);
                _logger?.LogInformation("Connected to hub at {HubUrl}", _options.HubUrl);
                return;
            }
            catch (Exception ex)
            {
                retryCount++;
                _logger?.LogWarning(ex, "Failed to connect to hub (attempt {Attempt}/{MaxRetries})", 
                    retryCount, _options.MaxRetries);

                if (retryCount >= _options.MaxRetries)
                {
                    throw new Shared.Exceptions.ConnectionFailedException(
                        $"Failed to connect to hub after {_options.MaxRetries} attempts", ex);
                }

                await Task.Delay(_options.RetryDelay, cancellationToken);
            }
        }
    }

    private async Task RegisterServiceAsync()
    {
        var registration = new ServiceRegistration
        {
            ServiceId = _options.ServiceId,
            ServiceName = _options.ServiceName,
            Functions = _functions.Values.ToList(),
            HealthEndpoint = _options.HealthEndpoint,
            Status = ServiceStatus.Active
        };

        _instanceId = await _hubConnection!.InvokeAsync<string>(HubMethods.RegisterService, registration);
        _logger?.LogInformation("Service registered with instance ID: {InstanceId}", _instanceId);
    }

    private void RegisterHubHandlers()
    {
        // Handle job assignments
        _hubConnection!.On<JobNotification>(HubMethods.OnJobAssigned, HandleJobAsync);

        // Handle channel messages
        _hubConnection.On<string, object>(HubMethods.OnChannelMessage, (channelName, message) =>
        {
            if (_channelSubscriptions.TryGetValue(channelName, out var handler))
            {
                try
                {
                    handler(message);
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Error handling channel message from {ChannelName}", channelName);
                }
            }
        });

        // Handle job rejections
        _hubConnection.On<string>(HubMethods.JobRejected, (jobId) =>
        {
            _logger?.LogWarning("Job rejected: {JobId}", jobId);
        });

        // Handle reconnection
        _hubConnection.Reconnecting += error =>
        {
            _logger?.LogWarning(error, "Connection lost. Attempting to reconnect...");
            return Task.CompletedTask;
        };

        _hubConnection.Reconnected += async connectionId =>
        {
            _logger?.LogInformation("Reconnected to hub. Re-registering service...");
            await RegisterServiceAsync();
        };

        _hubConnection.Closed += error =>
        {
            _logger?.LogError(error, "Connection closed");
            return Task.CompletedTask;
        };
    }

    private async Task HandleJobAsync(JobNotification notification)
    {
        _logger?.LogInformation("Received job: {JobId} for function {FunctionName}", 
            notification.JobId, notification.FunctionName);

        try
        {
            // Acknowledge receipt
            await _hubConnection!.InvokeAsync(HubMethods.AcknowledgeJob, notification.JobId);

            // Execute function
            if (!_functionHandlers.TryGetValue(notification.FunctionName, out var handler))
            {
                throw new InvalidOperationException($"No handler registered for function: {notification.FunctionName}");
            }

            var result = await handler(notification.Parameters);

            // Report completion
            await _hubConnection.InvokeAsync(HubMethods.CompleteJob, notification.JobId, result);

            _logger?.LogInformation("Job completed successfully: {JobId}", notification.JobId);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Job failed: {JobId}", notification.JobId);

            // Report failure
            try
            {
                await _hubConnection!.InvokeAsync(HubMethods.FailJob, notification.JobId, ex.Message);
            }
            catch (Exception reportEx)
            {
                _logger?.LogError(reportEx, "Failed to report job failure for {JobId}", notification.JobId);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();

        if (_hubConnection != null)
        {
            await _hubConnection.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }
}
