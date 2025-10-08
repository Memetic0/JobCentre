using System.Collections.Concurrent;
using JobCentre.Shared.Models;
using Microsoft.AspNetCore.SignalR;
using JobCentre.Hub.Hubs;
using JobCentre.Hub.Services.Interfaces;

namespace JobCentre.Hub.Services;

public class ChannelManager : IChannelManager
{
    private readonly ConcurrentDictionary<string, Channel> _channels = new();
    private readonly ConcurrentDictionary<string, ConcurrentQueue<ChannelMessage>> _messageHistory = new();
    private readonly IHubContext<JobCentreHub> _hubContext;
    private readonly ILogger<ChannelManager> _logger;

    public ChannelManager(
        IHubContext<JobCentreHub> hubContext,
        ILogger<ChannelManager> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public Task<Channel> CreateChannelAsync(string channelName, bool persistent = true, TimeSpan? retention = null)
    {
        var channel = new Channel
        {
            ChannelName = channelName,
            Persistent = persistent,
            RetentionPeriod = retention ?? TimeSpan.FromHours(24),
            CreatedAt = DateTime.UtcNow,
            Subscribers = new List<string>()
        };

        _channels.AddOrUpdate(channelName, channel, (_, _) => channel);
        _messageHistory.TryAdd(channelName, new ConcurrentQueue<ChannelMessage>());

        _logger.LogInformation("Channel created: {ChannelName}", channelName);

        return Task.FromResult(channel);
    }

    public async Task PublishToChannelAsync(string channelName, object message)
    {
        // Ensure channel exists
        if (!_channels.ContainsKey(channelName))
        {
            await CreateChannelAsync(channelName);
        }

        var channelMessage = new ChannelMessage
        {
            MessageId = Guid.NewGuid().ToString("N"),
            ChannelName = channelName,
            Payload = message,
            PublishedAt = DateTime.UtcNow
        };

        // Store in history if persistent
        var channel = _channels[channelName];
        if (channel.Persistent && _messageHistory.TryGetValue(channelName, out var history))
        {
            history.Enqueue(channelMessage);
            channel.MessageCount++;
        }

        // Broadcast to all subscribers via SignalR
        await _hubContext.Clients
            .Group($"channel:{channelName}")
            .SendAsync("OnChannelMessage", channelName, message);

        _logger.LogDebug("Message published to channel {ChannelName}", channelName);
    }

    public Task<IEnumerable<ChannelMessage>> GetChannelMessagesAsync(string channelName, int limit = 100)
    {
        if (!_messageHistory.TryGetValue(channelName, out var history))
        {
            return Task.FromResult(Enumerable.Empty<ChannelMessage>());
        }

        var messages = history.TakeLast(limit).ToList();
        return Task.FromResult<IEnumerable<ChannelMessage>>(messages);
    }

    public Task SubscribeToChannelAsync(string channelName, string subscriberId)
    {
        if (_channels.TryGetValue(channelName, out var channel))
        {
            if (!channel.Subscribers.Contains(subscriberId))
            {
                channel.Subscribers.Add(subscriberId);
                _logger.LogInformation("Subscriber {SubscriberId} added to channel {ChannelName}", 
                    subscriberId, channelName);
            }
        }

        return Task.CompletedTask;
    }

    public Task UnsubscribeFromChannelAsync(string channelName, string subscriberId)
    {
        if (_channels.TryGetValue(channelName, out var channel))
        {
            channel.Subscribers.Remove(subscriberId);
            _logger.LogInformation("Subscriber {SubscriberId} removed from channel {ChannelName}", 
                subscriberId, channelName);
        }

        return Task.CompletedTask;
    }

    public Task<Channel?> GetChannelAsync(string channelName)
    {
        _channels.TryGetValue(channelName, out var channel);
        return Task.FromResult(channel);
    }
}
