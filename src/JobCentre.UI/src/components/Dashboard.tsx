import { useEffect, useState } from 'react';
import { statisticsApi } from '../services/api';
import type { SystemStatistics } from '../services/api';
import { signalRService } from '../services/signalr';
import './Dashboard.css';

export default function Dashboard() {
  const [stats, setStats] = useState<SystemStatistics | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    loadStatistics();

    // Listen for real-time updates
    const handleJobUpdate = () => {
      loadStatistics();
    };

    signalRService.on('OnJobStatusChanged', handleJobUpdate);

    const interval = setInterval(loadStatistics, 5000);

    return () => {
      signalRService.off('OnJobStatusChanged', handleJobUpdate);
      clearInterval(interval);
    };
  }, []);

  const loadStatistics = async () => {
    try {
      const response = await statisticsApi.getSystem();
      setStats(response.data);
    } catch (error) {
      console.error('Failed to load statistics:', error);
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return <div className="loading">Loading statistics...</div>;
  }

  if (!stats) {
    return <div className="error">Failed to load statistics</div>;
  }

  const formatUptime = (seconds: number) => {
    const hours = Math.floor(seconds / 3600);
    const minutes = Math.floor((seconds % 3600) / 60);
    return `${hours}h ${minutes}m`;
  };

  const successRate = stats.totalJobsSubmitted > 0
    ? ((stats.totalJobsCompleted / stats.totalJobsSubmitted) * 100).toFixed(1)
    : '0.0';

  return (
    <div className="dashboard">
      <h1>JobCentre Dashboard</h1>

      <div className="stats-grid">
        <div className="stat-card">
          <h3>System Uptime</h3>
          <div className="stat-value">{formatUptime(stats.systemUptime)}</div>
        </div>

        <div className="stat-card">
          <h3>Active Services</h3>
          <div className="stat-value">{stats.registeredServices}</div>
          <div className="stat-label">{stats.activeInstances} instances</div>
        </div>

        <div className="stat-card">
          <h3>Active Channels</h3>
          <div className="stat-value">{stats.activeChannels}</div>
        </div>

        <div className="stat-card">
          <h3>Jobs/Second</h3>
          <div className="stat-value">{stats.jobsPerSecond.toFixed(2)}</div>
        </div>

        <div className="stat-card">
          <h3>Total Jobs Submitted</h3>
          <div className="stat-value">{stats.totalJobsSubmitted}</div>
        </div>

        <div className="stat-card success">
          <h3>Completed Jobs</h3>
          <div className="stat-value">{stats.totalJobsCompleted}</div>
          <div className="stat-label">{successRate}% success rate</div>
        </div>

        <div className="stat-card error">
          <h3>Failed Jobs</h3>
          <div className="stat-value">{stats.totalJobsFailed}</div>
        </div>

        <div className="stat-card">
          <h3>Pending Jobs</h3>
          <div className="stat-value">{stats.pendingJobs}</div>
        </div>

        <div className="stat-card processing">
          <h3>Processing Jobs</h3>
          <div className="stat-value">{stats.processingJobs}</div>
        </div>

        <div className="stat-card">
          <h3>Avg Duration</h3>
          <div className="stat-value">{stats.averageJobDuration.toFixed(2)}s</div>
        </div>
      </div>
    </div>
  );
}
