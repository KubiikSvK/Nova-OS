import { useQuery } from '@tanstack/react-query';
import { listAgents } from '../api/agents';
import { StatusBadge } from '../components/StatusBadge';
import type { AgentStatus } from '../types/api';

const toneFor: Record<AgentStatus['status'], 'success' | 'warning' | 'danger' | 'neutral'> = {
  Running: 'success',
  Idle: 'neutral',
  Failed: 'danger',
  Offline: 'neutral',
};

export function AgentsPage() {
  const { data: agents, isLoading, error } = useQuery({
    queryKey: ['agents'],
    queryFn: listAgents,
    refetchInterval: 15_000,
  });

  if (isLoading) return <p role="status">Loading agents…</p>;
  if (error) return <p role="alert">Failed to load agents: {error.message}</p>;

  return (
    <section aria-label="Agents" className="space-y-6">
      <h1 className="text-2xl font-semibold">Agents</h1>
      <p className="text-sm text-slate-500">Live status polled every 15 seconds.</p>

      <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        {agents?.map((agent) => (
          <li
            key={agent.id}
            className="rounded-lg bg-white p-4 shadow dark:bg-slate-800"
          >
            <div className="flex items-center justify-between">
              <h2 className="font-medium">{agent.name}</h2>
              <StatusBadge tone={toneFor[agent.status]}>{agent.status}</StatusBadge>
            </div>
            <p className="mt-1 text-sm text-slate-500">{agent.role}</p>
            <div className="mt-3">
              <div className="flex items-center justify-between text-xs text-slate-500">
                <span>Progress</span>
                <span>{agent.progress}%</span>
              </div>
              <div className="mt-1 h-2 w-full rounded bg-slate-200 dark:bg-slate-700">
                <div
                  className="h-2 rounded bg-nova-500"
                  style={{ width: `${Math.min(100, Math.max(0, agent.progress))}%` }}
                  data-testid={`agent-progress-${agent.id}`}
                />
              </div>
            </div>
            {agent.currentTask && (
              <p className="mt-2 text-sm text-slate-600 dark:text-slate-300">
                Task: {agent.currentTask}
              </p>
            )}
          </li>
        ))}
      </ul>
    </section>
  );
}