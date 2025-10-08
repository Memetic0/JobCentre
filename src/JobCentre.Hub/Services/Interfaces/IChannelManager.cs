using JobCentre.Shared.Models;

namespace JobCentre.Hub.Services.Interfaces;

public interface IChannelManager
{
    Task<Channel> CreateChannelAsync(string channelName, bool persistent = true, TimeSpan? retention = null);
    Task PublishToChannelAsync(string channelName, object message);
    Task<IEnumerable<ChannelMessage>> GetChannelMessagesAsync(string channelName, int limit = 100);
    Task SubscribeToChannelAsync(string channelName, string subscriberId);
    Task UnsubscribeFromChannelAsync(string channelName, string subscriberId);
    Task<Channel?> GetChannelAsync(string channelName);
}
