import { useEffect, useState } from 'react';
import { channelsApi } from '../services/api';
import type { Channel } from '../services/api';
import { signalRService } from '../services/signalr';
import './Channels.css';

export default function Channels() {
  const [channels, setChannels] = useState<Channel[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    loadChannels();

    const handleChannelUpdate = () => {
      loadChannels();
    };

    signalRService.on('OnChannelCreated', handleChannelUpdate);
    signalRService.on('OnMessagePublished', handleChannelUpdate);

    const interval = setInterval(loadChannels, 5000);

    return () => {
      signalRService.off('OnChannelCreated', handleChannelUpdate);
      signalRService.off('OnMessagePublished', handleChannelUpdate);
      clearInterval(interval);
    };
  }, []);

  const loadChannels = async () => {
    try {
      const response = await channelsApi.getAll();
      setChannels(response.data);
    } catch (error) {
      console.error('Failed to load channels:', error);
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return <div className="loading">Loading channels...</div>;
  }

  return (
    <div className="channels">
      <div className="channels-header">
        <h1>Active Channels ({channels.length})</h1>
        <div className="info-banner">
          <span className="info-icon">ℹ️</span>
          Channels are dynamically created when needed. View-only monitoring.
        </div>
      </div>

      {channels.length === 0 ? (
        <div className="empty-state">No active channels</div>
      ) : (
        <div className="channels-grid">
          {channels.map((channel) => (
            <div key={channel.channelName} className="channel-card">
              <div className="channel-header">
                <h3>{channel.channelName}</h3>
                {channel.persistent && (
                  <span className="badge persistent">Persistent</span>
                )}
              </div>

              <div className="channel-stats">
                <div className="stat">
                  <span className="stat-label">Messages</span>
                  <span className="stat-value">{channel.messageCount}</span>
                </div>
                <div className="stat">
                  <span className="stat-label">Subscribers</span>
                  <span className="stat-value">{channel.subscribers.length}</span>
                </div>
              </div>

              <div className="channel-info">
                <div className="info-row">
                  <span className="label">Created:</span>
                  <span className="value">
                    {new Date(channel.createdAt).toLocaleString()}
                  </span>
                </div>
                {channel.persistent && (
                  <div className="info-row">
                    <span className="label">Retention:</span>
                    <span className="value">{channel.retentionPeriod}</span>
                  </div>
                )}
              </div>

              {channel.subscribers.length > 0 && (
                <div className="subscribers-section">
                  <h4>Subscribers</h4>
                  <div className="subscribers-list">
                    {channel.subscribers.map((subscriber, index) => (
                      <div key={index} className="subscriber-item">
                        {subscriber}
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}
