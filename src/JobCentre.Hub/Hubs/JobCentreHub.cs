using JobCentre.Hub.Services;
using JobCentre.Hub.Services.Interfaces;
using JobCentre.Shared.Models;
using Microsoft.AspNetCore.SignalR;

namespace JobCentre.Hub.Hubs;

public class JobCentreHub : Microsoft.AspNetCore.SignalR.Hub
{
    private readonly IRegistryService _registryService;
    private readonly IJobQueueManager _jobQueueManager;
    private readonly IChannelManager _channelManager;
    private readonly IConnectionManager _connectionManager;
    private readonly ILockManager _lockManager;
    private readonly ILogger<JobCentreHub> _logger;

    public JobCentreHub(
        IRegistryService registryService,
        IJobQueueManager jobQueueManager,
        IChannelManager channelManager,
        IConnectionManager connectionManager,
        ILockManager lockManager,
        ILogger<JobCentreHub> logger)
    {
        _registryService = registryService;
        _jobQueueManager = jobQueueManager;
        _channelManager = channelManager;
        _connectionManager = connectionManager;
        _lockManager = lockManager;
        _logger = logger;
    }

    public async Task<string> RegisterService(ServiceRegistration registration)
    {
        var instanceId = $"{registration.ServiceId}-{Guid.NewGuid():N}";
        
        // Extract function names from FunctionDefinitions
        var functionNames = registration.Functions.Select(f => f.Name).ToList();
        
        // Register with ConnectionManager for connection tracking
        await _connectionManager.RegisterInstanceAsync(
            registration.ServiceId,
            instanceId,
            Context.ConnectionId,
            functionNames);

        // Register with RegistryService for service discovery
        await _registryService.RegisterServiceAsync(registration);

        _logger.LogInformation(
            "Service registered: {ServiceId}, Instance: {InstanceId}, Connection: {ConnectionId}",
            registration.ServiceId,
            instanceId,
            Context.ConnectionId);

        return instanceId;
    }

    public async Task AcknowledgeJob(string jobId)
    {
        var connectionId = Context.ConnectionId;
        var jobLock = await _lockManager.GetLockAsync(jobId);

        if (jobLock?.ConnectionId != connectionId)
        {
            await Clients.Caller.SendAsync("JobRejected", jobId);
            return;
        }

        // Extend timeout on acknowledgment
        await _lockManager.ExtendLockTimeoutAsync(jobId, TimeSpan.FromMinutes(30));
        await _jobQueueManager.UpdateJobStatusAsync(jobId, JobStatus.Processing);
        
        _logger.LogInformation("Job acknowledged: {JobId} by connection {ConnectionId}", jobId, connectionId);
    }

    public async Task CompleteJob(string jobId, object result)
    {
        var connectionId = Context.ConnectionId;
        var instance = await _connectionManager.GetInstanceByConnectionAsync(connectionId);

        if (instance == null)
        {
            _logger.LogWarning("Unknown instance trying to complete job: {JobId}", jobId);
            return;
        }

        // Release lock
        await _lockManager.ReleaseLockAsync(jobId);

        // Decrement instance load
        await _connectionManager.DecrementInstanceLoadAsync(instance.InstanceId);

        // Update job
        await _jobQueueManager.CompleteJobAsync(jobId, result);

        // Publish to channel
        var job = await _jobQueueManager.GetJobByIdAsync(jobId);
        if (job != null)
        {
            var function = await _registryService.GetFunctionDefinitionAsync(job.FunctionName);
            if (function != null)
            {
                await _channelManager.PublishToChannelAsync(function.OutputChannel, result);
            }
        }

        _logger.LogInformation("Job completed: {JobId} by instance {InstanceId}", jobId, instance.InstanceId);
    }

    public async Task FailJob(string jobId, string errorMessage)
    {
        var connectionId = Context.ConnectionId;
        var instance = await _connectionManager.GetInstanceByConnectionAsync(connectionId);

        if (instance == null) return;

        await _lockManager.ReleaseLockAsync(jobId);
        await _connectionManager.DecrementInstanceLoadAsync(instance.InstanceId);
        await _jobQueueManager.FailJobAsync(jobId, errorMessage);

        _logger.LogError("Job failed: {JobId}, Error: {Error}", jobId, errorMessage);
    }

    public async Task SubscribeToChannel(string channelName)
    {
        var connectionId = Context.ConnectionId;
        await _channelManager.SubscribeToChannelAsync(channelName, connectionId);
        await Groups.AddToGroupAsync(connectionId, $"channel:{channelName}");
        
        _logger.LogInformation("Client subscribed to channel: {ChannelName}", channelName);
    }

    public async Task UnsubscribeFromChannel(string channelName)
    {
        var connectionId = Context.ConnectionId;
        await _channelManager.UnsubscribeFromChannelAsync(channelName, connectionId);
        await Groups.RemoveFromGroupAsync(connectionId, $"channel:{channelName}");
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var connectionId = Context.ConnectionId;
        var instance = await _connectionManager.GetInstanceByConnectionAsync(connectionId);

        if (instance != null)
        {
            // Mark instance as disconnected
            await _connectionManager.UpdateInstanceStatusAsync(instance.InstanceId, InstanceStatus.Disconnected);

            // Release all jobs locked by this instance
            var lockedJobs = await _lockManager.GetJobsByConnectionAsync(connectionId);
            foreach (var jobId in lockedJobs)
            {
                await _lockManager.ReleaseLockAsync(jobId);
                await _jobQueueManager.RequeueJobAsync(jobId);
                _logger.LogWarning("Job requeued due to disconnect: {JobId}", jobId);
            }

            _logger.LogWarning(
                "Service instance disconnected: {InstanceId}, Connection: {ConnectionId}",
                instance.InstanceId,
                connectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
