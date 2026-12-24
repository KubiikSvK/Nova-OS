import { NavLink, Outlet } from 'react-router-dom';
import {
  BarChart3,
  Cpu,
  GitBranch,
  Home,
  Play,
  Settings,
} from 'lucide-react';
import { useSettingsStore } from '../../stores/settings';

const navItems = [
  { to: '/dashboard', label: 'Dashboard', icon: Home },
  { to: '/projects', label: 'Projects', icon: BarChart3 },
  { to: '/agents', label: 'Agents', icon: Cpu },
  { to: '/workflow', label: 'Workflow', icon: Play },
  { to: '/git', label: 'Git', icon: GitBranch },
  { to: '/config', label: 'Configuration', icon: Settings },
];

export function Layout() {
  const sidebarCollapsed = useSettingsStore((state) => state.sidebarCollapsed);
  const setSidebarCollapsed = useSettingsStore((state) => state.setSidebarCollapsed);

  return (
    <div className="flex min-h-screen bg-slate-100 dark:bg-slate-900">
      <aside
        className={`${
          sidebarCollapsed ? 'w-16' : 'w-56'
        } shrink-0 bg-slate-900 text-white transition-all duration-200`}
      >
        <div className="flex items-center justify-between px-4 py-5">
          {!sidebarCollapsed && <span className="text-lg font-bold">NØVA Autopilot</span>}
          <button
            type="button"
            onClick={() => setSidebarCollapsed(!sidebarCollapsed)}
            aria-label={sidebarCollapsed ? 'Expand sidebar' : 'Collapse sidebar'}
            className="rounded p-1 hover:bg-slate-800"
          >
            {sidebarCollapsed ? '»' : '«'}
          </button>
        </div>
        <nav aria-label="Main navigation" className="flex flex-col gap-1 px-2">
          {navItems.map(({ to, label, icon: Icon }) => (
            <NavLink
              key={to}
              to={to}
              className={({ isActive }) =>
                `flex items-center gap-3 rounded px-3 py-2 text-sm ${
                  isActive
                    ? 'bg-nova-600 text-white'
                    : 'text-slate-300 hover:bg-slate-800'
                }`
              }
            >
              <Icon size={18} aria-hidden="true" />
              {!sidebarCollapsed && <span>{label}</span>}
            </NavLink>
          ))}
        </nav>
      </aside>
      <main className="min-w-0 flex-1 p-6">
        <Outlet />
      </main>
    </div>
  );
}