import axios from 'axios';

const API_BASE_URL = import.meta.env.VITE_API_URL || '/api';

export interface ServiceRegistration {
  serviceId: string;
  serviceName: string;
  functions: FunctionDefinition[];
  status: string;
  registeredAt: string;
  lastHeartbeat?: string;
}

export interface FunctionDefinition {
  name: string;
  description?: string;
  outputChannel: string;
}

export interface Job {
  jobId: string;
  functionName: string;
  status: string;
  priority: string;
  submittedAt: string;
  startedAt?: string;
  completedAt?: string;
  assignedTo?: string;
}

export interface SystemStatistics {
  timestamp: string;
  totalJobsSubmitted: number;
  totalJobsCompleted: number;
  totalJobsFailed: number;
  pendingJobs: number;
  processingJobs: number;
  registeredServices: number;
  activeInstances: number;
  activeChannels: number;
  jobsPerSecond: number;
  averageJobDuration: number;
  systemUptime: number;
}

export interface Channel {
  channelName: string;
  persistent: boolean;
  retentionPeriod: string;
  createdAt: string;
  subscribers: string[];
  messageCount: number;
}

const api = axios.create({
  baseURL: API_BASE_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

export const servicesApi = {
  getAll: () => api.get<{ services: ServiceRegistration[] }>('/services'),
  getById: (id: string) => api.get<ServiceRegistration>(`/services/${id}`),
};

export const jobsApi = {
  getHistory: () => api.get<Job[]>('/jobs/history'),
  getById: (id: string) => api.get<Job>(`/jobs/${id}`),
  submit: (data: { functionName: string; parameters: Record<string, unknown>; priority: string }) =>
    api.post('/jobs/submit', data),
};

export const statisticsApi = {
  getSystem: () => api.get<SystemStatistics>('/statistics/system'),
};

export const channelsApi = {
  getAll: () => api.get<Channel[]>('/channels'),
  getById: (name: string) => api.get<Channel>(`/channels/${name}`),
  getMessages: (name: string, limit?: number) =>
    api.get(`/channels/${name}/messages`, { params: { limit } }),
};
