import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import toast from 'react-hot-toast';
import { createProject, deleteProject, listProjects } from '../api/projects';
import { StatusBadge } from '../components/StatusBadge';

export function ProjectsPage() {
  const queryClient = useQueryClient();
  const [name, setName] = useState('');

  const { data: projects, isLoading, error } = useQuery({
    queryKey: ['projects'],
    queryFn: listProjects,
  });

  const createMutation = useMutation({
    mutationFn: (newName: string) => createProject({ name: newName }),
    onSuccess: () => {
      toast.success('Project created');
      void queryClient.invalidateQueries({ queryKey: ['projects'] });
    },
    onError: (err) => toast.error(err.message ?? 'Failed to create project'),
  });

  const deleteMutation = useMutation({
    mutationFn: (id: string) => deleteProject(id),
    onSuccess: () => {
      toast.success('Project deleted');
      void queryClient.invalidateQueries({ queryKey: ['projects'] });
    },
    onError: (err) => toast.error(err.message ?? 'Failed to delete project'),
  });

  if (isLoading) return <p role="status">Loading projects…</p>;
  if (error) return <p role="alert">Failed to load projects: {error.message}</p>;

  return (
    <section aria-label="Projects" className="space-y-6">
      <h1 className="text-2xl font-semibold">Projects</h1>

      <form
        className="flex gap-2"
        onSubmit={(event) => {
          event.preventDefault();
          const trimmed = name.trim();
          if (!trimmed) return;
          createMutation.mutate(trimmed);
          setName('');
        }}
      >
        <input
          aria-label="New project name"
          value={name}
          onChange={(event) => setName(event.target.value)}
          placeholder="Project name"
          className="rounded border border-slate-300 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800"
        />
        <button
          type="submit"
          disabled={createMutation.isPending || !name.trim()}
          className="rounded bg-nova-600 px-4 py-2 text-sm text-white disabled:opacity-50"
        >
          Create
        </button>
      </form>

      <ul className="divide-y divide-slate-200 rounded-lg bg-white shadow dark:divide-slate-700 dark:bg-slate-800">
        {projects?.length === 0 && (
          <li className="p-4 text-sm text-slate-500">No projects yet.</li>
        )}
        {projects?.map((project) => (
          <li key={project.id} className="flex items-center justify-between p-4">
            <div>
              <p className="font-medium">{project.name}</p>
              <p className="text-xs text-slate-500">Source: {project.sourcePath ?? '—'}</p>
            </div>
            <div className="flex items-center gap-3">
              <StatusBadge
                tone={
                  project.status === 'Built'
                    ? 'success'
                    : project.status === 'Failed'
                      ? 'danger'
                      : 'neutral'
                }
              >
                {project.status}
              </StatusBadge>
              <button
                type="button"
                aria-label={`Delete ${project.name}`}
                disabled={deleteMutation.isPending}
                onClick={() => deleteMutation.mutate(project.id)}
                className="rounded border border-rose-300 px-3 py-1 text-sm text-rose-700 disabled:opacity-50"
              >
                Delete
              </button>
            </div>
          </li>
        ))}
      </ul>
    </section>
  );
}