import { apiClient } from './client';

export interface WorkflowSummary {
  id: string;
  name: string;
  status: 'Running' | 'Completed' | 'Failed';
  progress: number;
  startedAt: string;
}

export async function listWorkflows(): Promise<WorkflowSummary[]> {
  const response = await apiClient.get<WorkflowSummary[]>('/api/workflows');
  return response.data;
}

export async function startWorkflow(name: string): Promise<{ id: string; status: string }> {
  const response = await apiClient.post<{ id: string; status: string }>('/api/workflows/start', { name });
  return response.data;
}

export async function stopWorkflow(id: string): Promise<void> {
  await apiClient.post(`/api/workflows/${id}/stop`);
}

export interface WorkflowLogEntry {
  timestamp: string;
  line: string;
}

export async function streamWorkflowLogs(id: string, onLog: (entry: WorkflowLogEntry) => void): Promise<void> {
  const response = await apiClient.post<{ entries: WorkflowLogEntry[] }>(`/api/workflows/${id}/logs`, {});
  for (const entry of response.data.entries) onLog(entry);
}

export async function cancelWorkflow(id: string): Promise<void> {
  await apiClient.post(`/api/workflows/${id}/cancel`);
}