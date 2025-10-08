import * as signalR from '@microsoft/signalr';

const HUB_URL = import.meta.env.VITE_HUB_URL || '/jobcentrehub';

class SignalRService {
  private connection: signalR.HubConnection | null = null;
  private listeners: Map<string, Set<(...args: unknown[]) => void>> = new Map();

  async connect() {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      return;
    }

    this.connection = new signalR.HubConnectionBuilder()
      .withUrl(HUB_URL)
      .withAutomaticReconnect()
      .configureLogging(signalR.LogLevel.Information)
      .build();

    this.connection.onreconnecting(() => {
      console.log('SignalR reconnecting...');
    });

    this.connection.onreconnected(() => {
      console.log('SignalR reconnected');
    });

    this.connection.onclose(() => {
      console.log('SignalR connection closed');
    });

    try {
      await this.connection.start();
      console.log('SignalR connected');
      this.reregisterListeners();
    } catch (err) {
      console.error('SignalR connection error:', err);
      setTimeout(() => this.connect(), 5000);
    }
  }

  disconnect() {
    if (this.connection) {
      this.connection.stop();
      this.connection = null;
    }
  }

  on(methodName: string, callback: (...args: unknown[]) => void) {
    if (!this.listeners.has(methodName)) {
      this.listeners.set(methodName, new Set());
    }
    this.listeners.get(methodName)!.add(callback);

    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      this.connection.on(methodName, callback);
    }
  }

  off(methodName: string, callback: (...args: unknown[]) => void) {
    const listeners = this.listeners.get(methodName);
    if (listeners) {
      listeners.delete(callback);
      if (listeners.size === 0) {
        this.listeners.delete(methodName);
      }
    }

    if (this.connection) {
      this.connection.off(methodName, callback);
    }
  }

  private reregisterListeners() {
    if (!this.connection) return;

    this.listeners.forEach((callbacks, methodName) => {
      callbacks.forEach((callback) => {
        this.connection!.on(methodName, callback);
      });
    });
  }

  async subscribeToChannel(channelName: string) {
    if (this.connection?.state === signalR.HubConnectionState.Connected) {
      try {
        await this.connection.invoke('SubscribeToChannel', channelName);
        console.log(`Subscribed to channel: ${channelName}`);
      } catch (err) {
        console.error(`Error subscribing to channel ${channelName}:`, err);
      }
    }
  }
}

export const signalRService = new SignalRService();
