using JobCentre.Hub.Hubs;
using JobCentre.Hub.Services.Interfaces;
using JobCentre.Shared.Models;
using Microsoft.AspNetCore.SignalR;
using SystemChannel = System.Threading.Channels.Channel;

namespace JobCentre.Hub.Services;

/// <summary>
/// Background service that processes the job queue and assigns jobs to workers
/// Uses an event-driven approach with a channel for job notifications
/// </summary>
public class JobDispatcherService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<JobDispatcherService> _logger;
    private readonly System.Threading.Channels.Channel<string> _jobNotificationChannel;

    public JobDispatcherService(
        IServiceProvider serviceProvider,
        ILogger<JobDispatcherService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _jobNotificationChannel = SystemChannel.CreateUnbounded<string>();
    }

    /// <summary>
    /// Notify the dispatcher that a new job was submitted
    /// </summary>
    public void NotifyJobSubmitted(string functionName)
    {
        _jobNotificationChannel.Writer.TryWrite(functionName);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Job Dispatcher Service starting (event-driven mode)...");

        await foreach (var functionName in _jobNotificationChannel.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await ProcessJobsForFunction(functionName, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing jobs for function {FunctionName}", functionName);
            }
        }

        _logger.LogInformation("Job Dispatcher Service stopped");
    }

    private async Task ProcessJobsForFunction(string functionName, CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var jobQueueManager = scope.ServiceProvider.GetRequiredService<IJobQueueManager>();
        var routerEngine = scope.ServiceProvider.GetRequiredService<IRouterEngine>();
        var hubContext = scope.ServiceProvider.GetRequiredService<IHubContext<JobCentreHub>>();
        var connectionManager = scope.ServiceProvider.GetRequiredService<IConnectionManager>();

        // Process all available jobs for this function
        while (!stoppingToken.IsCancellationRequested)
        {
            var job = await jobQueueManager.GetNextJobAsync(functionName);
            if (job == null) break;

            // Route job to an available instance
            var instanceId = await routerEngine.RouteJobAsync(job);

            if (instanceId != null)
            {
                // Update job status
                await jobQueueManager.UpdateJobStatusAsync(job.JobId, JobStatus.Processing);

                // Send job to worker via SignalR
                var notification = new JobNotification
                {
                    JobId = job.JobId,
                    FunctionName = job.FunctionName,
                    Parameters = job.Parameters,
                    AssignedAt = DateTime.UtcNow
                };

                // Get connection ID for this instance
                var instances = await connectionManager.GetInstancesByFunctionAsync(functionName);
                var instance = instances.FirstOrDefault(i => i.InstanceId == instanceId);

                if (instance != null)
                {
                    await hubContext.Clients.Client(instance.ConnectionId)
                        .SendAsync("OnJobAssigned", notification, stoppingToken);

                    _logger.LogInformation(
                        "Assigned job {JobId} to instance {InstanceId} (function: {FunctionName})",
                        job.JobId, instanceId, functionName);
                }
                else
                {
                    _logger.LogWarning(
                        "Instance {InstanceId} not found for job {JobId}",
                        instanceId, job.JobId);
                }
            }
            else
            {
                // No available instance, put job back and break
                _logger.LogDebug(
                    "No available instance for job {JobId} (function: {FunctionName})",
                    job.JobId, functionName);
                break;
            }
        }
    }
}
