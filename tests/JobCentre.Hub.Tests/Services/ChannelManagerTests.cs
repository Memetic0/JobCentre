using JobCentre.Hub.Hubs;
using JobCentre.Hub.Services;
using JobCentre.Shared.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace JobCentre.Hub.Tests.Services;

public class ChannelManagerTests
{
    private readonly Mock<IHubContext<JobCentreHub>> _mockHubContext;
    private readonly Mock<IHubClients> _mockClients;
    private readonly Mock<IClientProxy> _mockClientProxy;
    private readonly ChannelManager _manager;

    public ChannelManagerTests()
    {
        _mockHubContext = new Mock<IHubContext<JobCentreHub>>();
        _mockClients = new Mock<IHubClients>();
        _mockClientProxy = new Mock<IClientProxy>();

        _mockHubContext.Setup(h => h.Clients).Returns(_mockClients.Object);
        _mockClients.Setup(c => c.Group(It.IsAny<string>())).Returns(_mockClientProxy.Object);

        _manager = new ChannelManager(_mockHubContext.Object, NullLogger<ChannelManager>.Instance);
    }

    [Fact]
    public async Task CreateChannelAsync_ShouldCreateChannel()
    {
        // Arrange
        var channelName = "test-channel";

        // Act
        var result = await _manager.CreateChannelAsync(channelName);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(channelName, result.ChannelName);
        Assert.True(result.Persistent);
        Assert.NotEqual(default, result.CreatedAt);
    }

    [Fact]
    public async Task CreateChannelAsync_WithCustomRetention_ShouldSetRetention()
    {
        // Arrange
        var channelName = "test-channel";
        var retention = TimeSpan.FromHours(12);

        // Act
        var result = await _manager.CreateChannelAsync(channelName, retention: retention);

        // Assert
        Assert.Equal(retention, result.RetentionPeriod);
    }

    [Fact]
    public async Task PublishToChannelAsync_ShouldCreateChannelIfNotExists()
    {
        // Arrange
        var channelName = "new-channel";
        var message = new { data = "test" };

        // Act
        await _manager.PublishToChannelAsync(channelName, message);

        // Assert
        var channel = await _manager.GetChannelAsync(channelName);
        Assert.NotNull(channel);
    }

    [Fact]
    public async Task PublishToChannelAsync_ShouldBroadcastMessage()
    {
        // Arrange
        var channelName = "test-channel";
        var message = new { data = "test" };
        await _manager.CreateChannelAsync(channelName);

        // Act
        await _manager.PublishToChannelAsync(channelName, message);

        // Assert
        _mockClientProxy.Verify(
            c => c.SendCoreAsync(
                "OnChannelMessage",
                It.Is<object[]>(args => args.Length == 2 && args[0].ToString() == channelName),
                default),
            Times.Once);
    }

    [Fact]
    public async Task PublishToChannelAsync_PersistentChannel_ShouldStoreMessage()
    {
        // Arrange
        var channelName = "test-channel";
        var message = new { data = "test" };
        await _manager.CreateChannelAsync(channelName, persistent: true);

        // Act
        await _manager.PublishToChannelAsync(channelName, message);

        // Assert
        var messages = await _manager.GetChannelMessagesAsync(channelName);
        Assert.Single(messages);
        Assert.Equal(channelName, messages.First().ChannelName);
    }

    [Fact]
    public async Task GetChannelMessagesAsync_NonExistentChannel_ShouldReturnEmpty()
    {
        // Arrange
        var channelName = "non-existent";

        // Act
        var messages = await _manager.GetChannelMessagesAsync(channelName);

        // Assert
        Assert.Empty(messages);
    }

    [Fact]
    public async Task GetChannelMessagesAsync_ShouldRespectLimit()
    {
        // Arrange
        var channelName = "test-channel";
        await _manager.CreateChannelAsync(channelName);
        
        for (int i = 0; i < 10; i++)
        {
            await _manager.PublishToChannelAsync(channelName, new { id = i });
        }

        // Act
        var messages = await _manager.GetChannelMessagesAsync(channelName, limit: 5);

        // Assert
        Assert.Equal(5, messages.Count());
    }

    [Fact]
    public async Task SubscribeToChannelAsync_ShouldAddSubscriber()
    {
        // Arrange
        var channelName = "test-channel";
        var subscriberId = "subscriber-1";
        await _manager.CreateChannelAsync(channelName);

        // Act
        await _manager.SubscribeToChannelAsync(channelName, subscriberId);

        // Assert
        var channel = await _manager.GetChannelAsync(channelName);
        Assert.Contains(subscriberId, channel!.Subscribers);
    }

    [Fact]
    public async Task SubscribeToChannelAsync_DuplicateSubscriber_ShouldNotAddTwice()
    {
        // Arrange
        var channelName = "test-channel";
        var subscriberId = "subscriber-1";
        await _manager.CreateChannelAsync(channelName);

        // Act
        await _manager.SubscribeToChannelAsync(channelName, subscriberId);
        await _manager.SubscribeToChannelAsync(channelName, subscriberId);

        // Assert
        var channel = await _manager.GetChannelAsync(channelName);
        Assert.Single(channel!.Subscribers);
    }

    [Fact]
    public async Task UnsubscribeFromChannelAsync_ShouldRemoveSubscriber()
    {
        // Arrange
        var channelName = "test-channel";
        var subscriberId = "subscriber-1";
        await _manager.CreateChannelAsync(channelName);
        await _manager.SubscribeToChannelAsync(channelName, subscriberId);

        // Act
        await _manager.UnsubscribeFromChannelAsync(channelName, subscriberId);

        // Assert
        var channel = await _manager.GetChannelAsync(channelName);
        Assert.DoesNotContain(subscriberId, channel!.Subscribers);
    }

    [Fact]
    public async Task GetChannelAsync_NonExistentChannel_ShouldReturnNull()
    {
        // Arrange
        var channelName = "non-existent";

        // Act
        var channel = await _manager.GetChannelAsync(channelName);

        // Assert
        Assert.Null(channel);
    }

    [Fact]
    public async Task PublishToChannelAsync_MultipleMessages_ShouldIncrementMessageCount()
    {
        // Arrange
        var channelName = "test-channel";
        await _manager.CreateChannelAsync(channelName);

        // Act
        await _manager.PublishToChannelAsync(channelName, new { id = 1 });
        await _manager.PublishToChannelAsync(channelName, new { id = 2 });
        await _manager.PublishToChannelAsync(channelName, new { id = 3 });

        // Assert
        var channel = await _manager.GetChannelAsync(channelName);
        Assert.Equal(3, channel!.MessageCount);
    }
}
