export interface ProjectSummary {
  id: string;
  name: string;
  status: 'NotConfigured' | 'Configured' | 'Building' | 'Built' | 'Failed';
  sourcePath: string | null;
  modifiedAt: string;
}

export interface AgentStatus {
  id: string;
  name: string;
  role: string;
  status: 'Running' | 'Idle' | 'Failed' | 'Offline';
  progress: number;
  currentTask: string | null;
  startedAt: string | null;
  lastHeartbeatAt: string | null;
}

export interface WorkflowProgress {
  workflowId: string;
  progress: number;
  status: 'Running' | 'Completed' | 'Failed';
  log: string;
}

export interface GitRepoSummary {
  path: string;
  name: string;
  branch: string;
  isClean: boolean;
  lastCommitMessage: string | null;
  lastCommitAt: string | null;
}

export interface GitEventPayload {
  type: 'push' | 'pull' | 'commit' | 'checkout';
  repoPath: string;
  message: string;
  timestamp: string;
}

export interface GitCommitRequest {
  repoPath: string;
  message: string;
  files: string[];
}

export interface GitPullResult {
  repoPath: string;
  output: string;
  success: boolean;
}

export interface ProfileSummary {
  id: string;
  name: string;
  description: string;
}

export interface LocalizedString {
  key: string;
  value: string;
  culture: string;
}

export interface ApiError {
  code: string;
  message: string;
  details?: string[];
}

export interface SignalRParsedEvent {
  event: 'AgentsUpdated' | 'WorkflowProgress' | 'ProjectChanged' | 'GitEvent';
  payload: AgentStatus[] | WorkflowProgress | ProjectSummary | GitEventPayload;
}