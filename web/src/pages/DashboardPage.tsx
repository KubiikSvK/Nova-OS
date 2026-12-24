import { useQuery } from '@tanstack/react-query';
import { listAgents } from '../api/agents';
import { listWorkflows } from '../api/workflows';
import { listProjects } from '../api/projects';
import { StatusBadge } from '../components/StatusBadge';

export function DashboardPage() {
  const agents = useQuery({ queryKey: ['agents'], queryFn: listAgents });
  const workflows = useQuery({ queryKey: ['workflows'], queryFn: listWorkflows });
  const projects = useQuery({ queryKey: ['projects'], queryFn: listProjects });

  if (agents.isLoading || workflows.isLoading || projects.isLoading) {
    return <p role="status">Loading dashboard…</p>;
  }

  if (agents.error || workflows.error || projects.error) {
    return <p role="alert">Failed to load dashboard data.</p>;
  }

  const agentList = agents.data ?? [];
  const workflowList = workflows.data ?? [];
  const projectList = projects.data ?? [];

  const activeAgents = agentList.filter((agent) => agent.status === 'Running').length;
  const runningWorkflows = workflowList.filter((workflow) => workflow.status === 'Running').length;

  return (
    <section aria-label="Dashboard overview" className="space-y-6">
      <h1 className="text-2xl font-semibold">Dashboard</h1>

      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <StatCard label="Projects" value={String(projectList.length)} />
        <StatCard label="Active agents" value={`${activeAgents}/${agentList.length}`} />
        <StatCard label="Running workflows" value={String(runningWorkflows)} />
        <StatCard
          label="API status"
          value="Operational"
          tone="success"
        />
      </div>

      <div className="grid gap-4 lg:grid-cols-2">
        <section className="rounded-lg bg-white p-4 shadow dark:bg-slate-800" aria-label="Agents">
          <h2 className="mb-3 text-lg font-medium">Agents</h2>
          <ul className="divide-y divide-slate-200 dark:divide-slate-700">
            {agentList.map((agent) => (
              <li key={agent.id} className="flex items-center justify-between py-2">
                <span>{agent.name}</span>
                <StatusBadge tone={agent.status === 'Running' ? 'success' : 'neutral'}>
                  {agent.status}
                </StatusBadge>
              </li>
            ))}
          </ul>
        </section>

        <section className="rounded-lg bg-white p-4 shadow dark:bg-slate-800" aria-label="Workflows">
          <h2 className="mb-3 text-lg font-medium">Recent workflows</h2>
          <ul className="divide-y divide-slate-200 dark:divide-slate-700">
            {workflowList.slice(0, 5).map((workflow) => (
              <li key={workflow.id} className="flex items-center justify-between py-2">
                <span>{workflow.name}</span>
                <StatusBadge
                  tone={workflow.status === 'Completed' ? 'success' : 'warning'}
                >
                  {workflow.status} · {workflow.progress}%
                </StatusBadge>
              </li>
            ))}
          </ul>
        </section>
      </div>
    </section>
  );
}

function StatCard({
  label,
  value,
  tone,
}: {
  label: string;
  value: string;
  tone?: 'success' | 'warning' | 'danger';
}) {
  return (
    <div className="rounded-lg bg-white p-4 shadow dark:bg-slate-800">
      <p className="text-sm text-slate-500 dark:text-slate-400">{label}</p>
      <p className="mt-1 text-2xl font-semibold">{value}</p>
      {tone === 'success' && <StatusBadge tone="success">Healthy</StatusBadge>}
    </div>
  );
}