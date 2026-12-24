import type { ReactNode } from 'react';

export type BadgeTone = 'success' | 'warning' | 'danger' | 'neutral';

interface StatusBadgeProps {
  tone?: BadgeTone;
  children: ReactNode;
  title?: string;
}

const toneClasses: Record<BadgeTone, string> = {
  success: 'bg-emerald-100 text-emerald-800 dark:bg-emerald-900 dark:text-emerald-200',
  warning: 'bg-amber-100 text-amber-800 dark:bg-amber-900 dark:text-amber-200',
  danger: 'bg-rose-100 text-rose-800 dark:bg-rose-900 dark:text-rose-200',
  neutral: 'bg-slate-200 text-slate-700 dark:bg-slate-800 dark:text-slate-200',
};

export function StatusBadge({ tone = 'neutral', children, title }: StatusBadgeProps) {
  return (
    <span
      title={title}
      className={`inline-flex items-center rounded-full px-2.5 py-0.5 text-xs font-medium ${toneClasses[tone]}`}
    >
      {children}
    </span>
  );
}