import { useEffect, useState } from 'react';
import { jobsApi } from '../services/api';
import type { Job } from '../services/api';
import { signalRService } from '../services/signalr';
import './Jobs.css';

export default function Jobs() {
  const [jobs, setJobs] = useState<Job[]>([]);
  const [loading, setLoading] = useState(true);
  const [filter, setFilter] = useState<string>('all');

  useEffect(() => {
    loadJobs();

    const handleJobUpdate = () => {
      loadJobs();
    };

    signalRService.on('OnJobStatusChanged', handleJobUpdate);

    const interval = setInterval(loadJobs, 3000);

    return () => {
      signalRService.off('OnJobStatusChanged', handleJobUpdate);
      clearInterval(interval);
    };
  }, []);

  const loadJobs = async () => {
    try {
      const response = await jobsApi.getHistory();
      setJobs(response.data);
    } catch (error) {
      console.error('Failed to load jobs:', error);
    } finally {
      setLoading(false);
    }
  };

  const getStatusText = (status: string | number) => {
    if (typeof status === 'number') {
      return ['Pending', 'Processing', 'Completed', 'Failed'][status] || 'Unknown';
    }
    return status;
  };

  const getStatusClass = (status: string | number) => {
    const statusStr = typeof status === 'number' 
      ? ['Pending', 'Processing', 'Completed', 'Failed'][status] || 'Unknown'
      : status;
    
    switch (statusStr.toLowerCase()) {
      case 'completed':
        return 'success';
      case 'failed':
        return 'error';
      case 'processing':
        return 'processing';
      case 'pending':
        return 'pending';
      default:
        return '';
    }
  };

  const filteredJobs = jobs.filter((job) => {
    if (filter === 'all') return true;
    const statusStr = getStatusText(job.status);
    return statusStr.toLowerCase() === filter.toLowerCase();
  });

  const getDuration = (job: Job) => {
    if (!job.startedAt) return '-';
    const end = job.completedAt ? new Date(job.completedAt) : new Date();
    const start = new Date(job.startedAt);
    const duration = (end.getTime() - start.getTime()) / 1000;
    return `${duration.toFixed(2)}s`;
  };

  if (loading) {
    return <div className="loading">Loading jobs...</div>;
  }

  return (
    <div className="jobs">
      <div className="jobs-header">
        <h1>Jobs History ({filteredJobs.length})</h1>
        <div className="filters">
          <button
            className={filter === 'all' ? 'active' : ''}
            onClick={() => setFilter('all')}
          >
            All
          </button>
          <button
            className={filter === 'pending' ? 'active' : ''}
            onClick={() => setFilter('pending')}
          >
            Pending
          </button>
          <button
            className={filter === 'processing' ? 'active' : ''}
            onClick={() => setFilter('processing')}
          >
            Processing
          </button>
          <button
            className={filter === 'completed' ? 'active' : ''}
            onClick={() => setFilter('completed')}
          >
            Completed
          </button>
          <button
            className={filter === 'failed' ? 'active' : ''}
            onClick={() => setFilter('failed')}
          >
            Failed
          </button>
        </div>
      </div>

      {filteredJobs.length === 0 ? (
        <div className="empty-state">No jobs found</div>
      ) : (
        <div className="jobs-table-container">
          <table className="jobs-table">
            <thead>
              <tr>
                <th>Job ID</th>
                <th>Function</th>
                <th>Status</th>
                <th>Priority</th>
                <th>Assigned To</th>
                <th>Submitted</th>
                <th>Duration</th>
              </tr>
            </thead>
            <tbody>
              {filteredJobs.map((job) => (
                <tr key={job.jobId}>
                  <td>
                    <code className="job-id">{job.jobId.substring(0, 8)}</code>
                  </td>
                  <td className="function-name">{job.functionName}</td>
                  <td>
                    <span className={`status ${getStatusClass(job.status)}`}>
                      {getStatusText(job.status)}
                    </span>
                  </td>
                  <td>
                    <span className={`priority ${typeof job.priority === 'number' 
                      ? ['low', 'normal', 'high', 'critical'][job.priority] || 'normal'
                      : job.priority.toLowerCase()}`}>
                      {typeof job.priority === 'number' 
                        ? ['Low', 'Normal', 'High', 'Critical'][job.priority] || 'Normal'
                        : job.priority}
                    </span>
                  </td>
                  <td>{job.assignedTo || '-'}</td>
                  <td className="timestamp">
                    {new Date(job.submittedAt).toLocaleString()}
                  </td>
                  <td className="duration">{getDuration(job)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
