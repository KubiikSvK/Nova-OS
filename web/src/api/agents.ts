import { apiClient } from './client';
import type { AgentStatus } from '../types/api';

export async function listAgents(): Promise<AgentStatus[]> {
  const response = await apiClient.get<AgentStatus[]>('/api/agents');
  return response.data;
}

export async function getAgentStatus(agentId: string): Promise<AgentStatus> {
  const response = await apiClient.get<AgentStatus>(`/api/agents/${agentId}/status`);
  return response.data;
}