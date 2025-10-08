using System.ComponentModel.DataAnnotations;

namespace JobCentre.Shared.Models;

/// <summary>
/// Represents a pub/sub channel for results
/// </summary>
public class Channel
{
    [Required]
    public string ChannelName { get; set; } = string.Empty;
    
    public bool Persistent { get; set; }
    
    public TimeSpan RetentionPeriod { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public List<string> Subscribers { get; set; } = new();
    
    public int MessageCount { get; set; }
}

/// <summary>
/// Message published to a channel
/// </summary>
public class ChannelMessage
{
    public string MessageId { get; set; } = string.Empty;
    
    public string ChannelName { get; set; } = string.Empty;
    
    public object Payload { get; set; } = new();
    
    public DateTime PublishedAt { get; set; }
    
    public string? PublisherId { get; set; }
}

/// <summary>
/// Request to create a new channel
/// </summary>
public class CreateChannelRequest
{
    [Required]
    public string ChannelName { get; set; } = string.Empty;
    
    public bool Persistent { get; set; } = true;
    
    public string RetentionPeriod { get; set; } = "24h";
}

/// <summary>
/// Request to publish a message to a channel
/// </summary>
public class PublishMessageRequest
{
    [Required]
    public object Message { get; set; } = new();
    
    public string? PublisherId { get; set; }
}
