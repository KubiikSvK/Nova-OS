import { apiClient } from './client';
import type { ProjectSummary } from '../types/api';

export async function listProjects(): Promise<ProjectSummary[]> {
  const response = await apiClient.get<ProjectSummary[]>('/api/projects');
  return response.data;
}

export async function getProject(id: string): Promise<ProjectSummary> {
  const response = await apiClient.get<ProjectSummary>(`/api/projects/${id}`);
  return response.data;
}

export interface CreateProjectPayload {
  name: string;
  sourcePath?: string | null;
}

export async function createProject(payload: CreateProjectPayload): Promise<ProjectSummary> {
  const response = await apiClient.post<ProjectSummary>('/api/projects', payload);
  return response.data;
}

export async function deleteProject(id: string): Promise<void> {
  await apiClient.delete(`/api/projects/${id}`);
}