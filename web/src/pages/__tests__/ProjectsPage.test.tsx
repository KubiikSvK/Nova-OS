import { describe, expect, it, vi, beforeEach } from 'vitest';
import { render, screen, waitFor, fireEvent } from '@testing-library/react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { MemoryRouter } from 'react-router-dom';
import type { ReactNode } from 'react';

vi.mock('../../api/projects', () => ({
  listProjects: vi.fn(),
  createProject: vi.fn(),
  deleteProject: vi.fn(),
  getProject: vi.fn(),
}));

import * as projectsApi from '../../api/projects';
import { ProjectsPage } from '../ProjectsPage';

const wrapper = ({ children }: { children: ReactNode }) => (
  <QueryClientProvider
    client={
      new QueryClient({
        defaultOptions: { queries: { retry: false } },
      })
    }
  >
    <MemoryRouter>{children}</MemoryRouter>
  </QueryClientProvider>
);

describe('ProjectsPage', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('lists projects and creates a new one', async () => {
    vi.mocked(projectsApi.listProjects).mockResolvedValue([
      { id: '1', name: 'alpha', status: 'Configured', sourcePath: null, modifiedAt: '2026-12-23T00:00:00Z' },
    ]);
    vi.mocked(projectsApi.createProject).mockResolvedValue({
      id: '2',
      name: 'beta',
      status: 'NotConfigured',
      sourcePath: null,
      modifiedAt: '2026-12-23T00:00:00Z',
    });

    render(<ProjectsPage />, { wrapper });

    await waitFor(() => expect(screen.getByText('alpha')).toBeInTheDocument());
    fireEvent.change(screen.getByLabelText('New project name'), { target: { value: 'beta' } });
    fireEvent.click(screen.getByRole('button', { name: 'Create' }));

    await waitFor(() =>
      expect(projectsApi.createProject).toHaveBeenCalledWith({ name: 'beta' }),
    );
  });

  it('shows an alert when the query fails', async () => {
    vi.mocked(projectsApi.listProjects).mockRejectedValue(
      new Error('boom'),
    );
    render(<ProjectsPage />, { wrapper });
    expect(await screen.findByRole('alert')).toHaveTextContent(/boom/);
  });
});