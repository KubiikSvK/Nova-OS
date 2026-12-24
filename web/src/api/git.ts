import { apiClient } from './client';
import type { GitCommitRequest, GitPullResult, GitRepoSummary } from '../types/api';

export async function listRepositories(): Promise<GitRepoSummary[]> {
  const response = await apiClient.get<GitRepoSummary[]>('/api/git/repos');
  return response.data;
}

export async function pullRepository(repoPath: string): Promise<GitPullResult> {
  const response = await apiClient.post<GitPullResult>('/api/git/pull', { repoPath });
  return response.data;
}

export async function commitRepository(payload: GitCommitRequest): Promise<{ success: boolean; commitHash: string }> {
  const response = await apiClient.post<{ success: boolean; commitHash: string }>('/api/git/commit', payload);
  return response.data;
}