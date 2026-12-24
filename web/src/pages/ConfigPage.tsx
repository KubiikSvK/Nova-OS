import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import toast from 'react-hot-toast';
import { createProfile, getLocalizationString, listProfiles } from '../api/config';
import { StatusBadge } from '../components/StatusBadge';

export function ConfigPage() {
  const queryClient = useQueryClient();
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [key, setKey] = useState('');
  const [culture, setCulture] = useState('en-US');

  const { data: profiles, isLoading, error } = useQuery({
    queryKey: ['profiles'],
    queryFn: listProfiles,
  });

  const createProfileMutation = useMutation({
    mutationFn: (payload: { name: string; description: string }) => createProfile(payload),
    onSuccess: () => {
      toast.success('Profile created');
      void queryClient.invalidateQueries({ queryKey: ['profiles'] });
    },
    onError: (err) => toast.error(err.message ?? 'Failed to create profile'),
  });

  const localizationQuery = useQuery({
    queryKey: ['localization', key, culture],
    queryFn: () => getLocalizationString(key, culture),
    enabled: key.length > 0,
  });

  if (isLoading) return <p role="status">Loading profiles…</p>;
  if (error) return <p role="alert">Failed to load profiles: {error.message}</p>;

  return (
    <section aria-label="Configuration" className="space-y-8">
      <h1 className="text-2xl font-semibold">Configuration</h1>

      <div className="grid gap-6 lg:grid-cols-2">
        <div className="space-y-3 rounded-lg bg-white p-4 shadow dark:bg-slate-800">
          <h2 className="text-lg font-medium">Profiles</h2>
          <ul className="divide-y divide-slate-200 dark:divide-slate-700">
            {profiles?.map((profile) => (
              <li key={profile.id} className="py-2">
                <p className="font-medium">{profile.name}</p>
                <p className="text-sm text-slate-500">{profile.description}</p>
              </li>
            ))}
          </ul>
          <form
            className="flex flex-col gap-2"
            onSubmit={(event) => {
              event.preventDefault();
              if (!name.trim()) return;
              createProfileMutation.mutate(
                { name: name.trim(), description: description.trim() },
              );
              setName('');
              setDescription('');
            }}
          >
            <input
              aria-label="New profile name"
              value={name}
              onChange={(event) => setName(event.target.value)}
              placeholder="Profile name"
              className="rounded border border-slate-300 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800"
            />
            <input
              aria-label="New profile description"
              value={description}
              onChange={(event) => setDescription(event.target.value)}
              placeholder="Description"
              className="rounded border border-slate-300 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800"
            />
            <button
              type="submit"
              disabled={createProfileMutation.isPending || !name.trim()}
              className="w-fit rounded bg-nova-600 px-4 py-2 text-sm text-white disabled:opacity-50"
            >
              Create profile
            </button>
          </form>
        </div>

        <div className="space-y-3 rounded-lg bg-white p-4 shadow dark:bg-slate-800">
          <h2 className="text-lg font-medium">Localization preview</h2>
          <div className="flex gap-2">
            <input
              aria-label="Localization key"
              value={key}
              onChange={(event) => setKey(event.target.value)}
              placeholder="Key (e.g. DashboardTaglineValue)"
              className="flex-1 rounded border border-slate-300 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800"
            />
            <select
              aria-label="Culture"
              value={culture}
              onChange={(event) => setCulture(event.target.value)}
              className="rounded border border-slate-300 px-3 py-2 text-sm dark:border-slate-700 dark:bg-slate-800"
            >
              <option value="en-US">en-US</option>
              <option value="cs-CZ">cs-CZ</option>
              <option value="sk-SK">sk-SK</option>
            </select>
          </div>
          {key.length > 0 &&
            (localizationQuery.isLoading ? (
              <p>Loading…</p>
            ) : localizationQuery.error ? (
              <StatusBadge tone="danger">Not found</StatusBadge>
            ) : (
              localizationQuery.data && (
                <div>
                  <p className="font-mono text-sm">{localizationQuery.data.value}</p>
                  <p className="text-xs text-slate-500">culture: {localizationQuery.data.culture}</p>
                </div>
              )
            ))}
        </div>
      </div>
    </section>
  );
}