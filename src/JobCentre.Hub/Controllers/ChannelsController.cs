using Microsoft.AspNetCore.Mvc;
using JobCentre.Hub.Services.Interfaces;

namespace JobCentre.Hub.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChannelsController : ControllerBase
{
    private readonly IChannelManager _channelManager;
    private readonly IRegistryService _registryService;
    private readonly ILogger<ChannelsController> _logger;

    public ChannelsController(
        IChannelManager channelManager,
        IRegistryService registryService,
        ILogger<ChannelsController> logger)
    {
        _channelManager = channelManager;
        _registryService = registryService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            // Get all services and extract their output channels
            var services = await _registryService.GetActiveServicesAsync();
            var channelNames = services
                .SelectMany(s => s.Functions.Select(f => f.OutputChannel))
                .Distinct()
                .ToList();

            var channels = new List<object>();
            foreach (var channelName in channelNames)
            {
                var channel = await _channelManager.GetChannelAsync(channelName);
                if (channel != null)
                {
                    channels.Add(new
                    {
                        channelName = channel.ChannelName,
                        persistent = channel.Persistent,
                        retentionPeriod = channel.RetentionPeriod.ToString(),
                        createdAt = channel.CreatedAt,
                        subscribers = channel.Subscribers.ToList(),
                        messageCount = channel.MessageCount
                    });
                }
            }

            return Ok(channels);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving channels");
            return StatusCode(500, new { error = "Failed to retrieve channels" });
        }
    }

    [HttpGet("{channelName}")]
    public async Task<IActionResult> GetById(string channelName)
    {
        try
        {
            var channel = await _channelManager.GetChannelAsync(channelName);
            if (channel == null)
            {
                return NotFound(new { error = $"Channel {channelName} not found" });
            }

            var result = new
            {
                channelName = channel.ChannelName,
                persistent = channel.Persistent,
                retentionPeriod = channel.RetentionPeriod.ToString(),
                createdAt = channel.CreatedAt,
                subscribers = channel.Subscribers.ToList(),
                messageCount = channel.MessageCount
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving channel {ChannelName}", channelName);
            return StatusCode(500, new { error = "Failed to retrieve channel" });
        }
    }

    [HttpGet("{channelName}/messages")]
    public async Task<IActionResult> GetMessages(string channelName, [FromQuery] int limit = 50)
    {
        try
        {
            var messages = await _channelManager.GetChannelMessagesAsync(channelName, limit);
            if (messages == null)
            {
                return NotFound(new { error = $"Channel {channelName} not found" });
            }

            return Ok(messages);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving messages for channel {ChannelName}", channelName);
            return StatusCode(500, new { error = "Failed to retrieve messages" });
        }
    }
}
