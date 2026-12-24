import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import toast from 'react-hot-toast';
import { cancelWorkflow, listWorkflows, startWorkflow, streamWorkflowLogs } from '../api/workflows';
import { StatusBadge } from '../components/StatusBadge';

export function WorkflowPage() {
  const queryClient = useQueryClient();
  const [name, setName] = useState('');
  const [logLines, setLogLines] = useState<string[]>([]);

  const { data: workflows, isLoading, error } = useQuery({
    queryKey: ['workflows'],
    queryFn: listWorkflows,
    refetchInterval: 5_000,
  });

  const startMutation = useMutation({
    mutationFn: (workflowName: string) => startWorkflow(workflowName),
    onSuccess: () => {
      toast.success('Workflow started');
      void queryClient.invalidateQueries({ queryKey: ['workflows'] });
    },
    onError: (err) => toast.error(err.message ?? 'Failed to start workflow'),
  });

  const cancelMutation = useMutation({
    mutationFn: (id: string) => cancelWorkflow(id),
    onSuccess: () => {
      toast.success('Workflow canceled');
      void queryClient.invalidateQueries({ queryKey: ['workflows'] });
    },
    onError: (err) => toast.error(err.message ?? 'Failed to cancel workflow'),
  });

  if (isLoading) return <p role="status">Loading workflows…</p>;
  if (error) return <p role="alert">Failed to load workflows: {error.message}</p>;

  return (
    <section aria-label="Workflow execution" className="space-y-6">
      <h1 className="text-2xl font-semibold">Workflow Execution</h1>

      <form
        className="flex gap-2"
        onSubmit={(event) => {
          event.preventDefault();
          const trimmed = name.trim();
          if (!trimmed) return;
          startMutation.mutate(trimmed);
          setName('');
        }}
      >
        <input
          aria-label="Workflow name"
          value={name}
          onChange={(event) => setName(event.target.value)}
          placeholder="Workflow name"
          className="rounded border border-slate-300 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800"
        />
        <button
          type="submit"
          disabled={startMutation.isPending || !name.trim()}
          className="rounded bg-nova-600 px-4 py-2 text-sm text-white disabled:opacity-50"
        >
          Start
        </button>
      </form>

      <ul className="divide-y divide-slate-200 rounded-lg bg-white shadow dark:divide-slate-700 dark:bg-slate-800">
        {workflows?.map((workflow) => (
          <li key={workflow.id} className="p-4">
            <div className="flex items-center justify-between">
              <div>
                <p className="font-medium">{workflow.name}</p>
                <p className="text-xs text-slate-500">Started: {workflow.startedAt}</p>
              </div>
              <div className="flex items-center gap-3">
                <StatusBadge
                  tone={workflow.status === 'Completed' ? 'success' : 'warning'}
                >
                  {workflow.status} · {workflow.progress}%
                </StatusBadge>
                <button
                  type="button"
                  aria-label={`Cancel ${workflow.name}`}
                  disabled={cancelMutation.isPending || workflow.status === 'Completed'}
                  onClick={() => cancelMutation.mutate(workflow.id)}
                  className="rounded border border-rose-300 px-3 py-1 text-sm text-rose-700 disabled:opacity-50"
                >
                  Cancel
                </button>
              </div>
            </div>
            <div className="mt-2 h-2 w-full rounded bg-slate-200 dark:bg-slate-700">
              <div
                className="h-2 rounded bg-nova-500"
                style={{ width: `${Math.min(100, Math.max(0, workflow.progress))}%` }}
              />
            </div>
          </li>
        ))}
      </ul>

      <section aria-label="Workflow logs" className="rounded-lg bg-slate-900 p-4 font-mono text-sm text-slate-100">
        <h2 className="mb-2 text-base font-medium text-white">Log stream</h2>
        <ol className="max-h-64 space-y-1 overflow-auto">
          {logLines.map((line, index) => (
            <li key={`${index}-${line}`}>{line}</li>
          ))}
        </ol>
        <button
          type="button"
          onClick={() => {
            const first = workflows?.[0];
            if (!first) return;
            void streamWorkflowLogs(first.id, (entry) =>
              setLogLines((lines) => [...lines.slice(-199), entry.line]),
            ).catch(() => toast.error('Failed to stream workflow logs'));
          }}
          className="mt-2 rounded bg-slate-700 px-3 py-1 text-sm text-white"
        >
          Stream logs
        </button>
      </section>
    </section>
  );
}