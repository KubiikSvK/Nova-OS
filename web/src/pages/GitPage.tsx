import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import toast from 'react-hot-toast';
import { commitRepository, listRepositories, pullRepository } from '../api/git';
import { StatusBadge } from '../components/StatusBadge';

export function GitPage() {
  const queryClient = useQueryClient();
  const [repoPath, setRepoPath] = useState('');
  const [message, setMessage] = useState('');

  const { data: repos, isLoading, error } = useQuery({
    queryKey: ['git-repos'],
    queryFn: listRepositories,
  });

  const pullMutation = useMutation({
    mutationFn: (path: string) => pullRepository(path),
    onSuccess: (result) => {
      if (result.success) {
        toast.success(`Pulled ${result.repoPath}`);
        void queryClient.invalidateQueries({ queryKey: ['git-repos'] });
      } else {
        toast.error(result.output || 'Pull failed');
      }
    },
    onError: (err) => toast.error(err.message ?? 'Pull failed'),
  });

  const commitMutation = useMutation({
    mutationFn: (payload: { repoPath: string; message: string; files: string[] }) =>
      commitRepository(payload),
    onSuccess: () => {
      toast.success('Committed');
      setMessage('');
      void queryClient.invalidateQueries({ queryKey: ['git-repos'] });
    },
    onError: (err) => toast.error(err.message ?? 'Commit failed'),
  });

  if (isLoading) return <p role="status">Loading repositories…</p>;
  if (error) return <p role="alert">Failed to load repositories: {error.message}</p>;

  return (
    <section aria-label="Git integration" className="space-y-6">
      <h1 className="text-2xl font-semibold">Git Integration</h1>

      <ul className="divide-y divide-slate-200 rounded-lg bg-white shadow dark:divide-slate-700 dark:bg-slate-800">
        {repos?.map((repo) => (
          <li key={repo.path} className="flex items-center justify-between p-4">
            <div>
              <p className="font-medium">{repo.name}</p>
              <p className="text-xs text-slate-500">
                {repo.path} · branch {repo.branch}
              </p>
            </div>
            <div className="flex items-center gap-3">
              <StatusBadge tone={repo.isClean ? 'success' : 'warning'}>
                {repo.isClean ? 'Clean' : 'Dirty'}
              </StatusBadge>
              <button
                type="button"
                aria-label={`Pull ${repo.name}`}
                disabled={pullMutation.isPending}
                onClick={() => pullMutation.mutate(repo.path)}
                className="rounded border border-slate-300 px-3 py-1 text-sm disabled:opacity-50"
              >
                Pull
              </button>
            </div>
          </li>
        ))}
      </ul>

      <form
        className="flex flex-col gap-2"
        onSubmit={(event) => {
          event.preventDefault();
          if (!repoPath.trim() || !message.trim()) return;
          commitMutation.mutate({
            repoPath: repoPath.trim(),
            message: message.trim(),
            files: [],
          });
          setRepoPath('');
        }}
      >
        <input
          aria-label="Repository path"
          value={repoPath}
          onChange={(event) => setRepoPath(event.target.value)}
          placeholder="/path/to/repo"
          className="rounded border border-slate-300 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800"
        />
        <textarea
          aria-label="Commit message"
          value={message}
          onChange={(event) => setMessage(event.target.value)}
          placeholder="Commit message"
          rows={3}
          className="rounded border border-slate-300 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800"
        />
        <button
          type="submit"
          disabled={commitMutation.isPending || !repoPath.trim() || !message.trim()}
          className="w-fit rounded bg-nova-600 px-4 py-2 text-sm text-white disabled:opacity-50"
        >
          Commit
        </button>
      </form>
    </section>
  );
}