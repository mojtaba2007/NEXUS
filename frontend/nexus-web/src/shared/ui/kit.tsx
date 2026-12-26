import type { ReactNode } from "react";
import { Icon } from "./Icon";

export function PageHeader({ title, lead, action }: { title: string; lead: string; action?: ReactNode }) {
  return (
    <header className="mb-6 flex flex-wrap items-end justify-between gap-4">
      <div>
        <h1 className="text-2xl font-extrabold md:text-3xl">{title}</h1>
        <p className="mt-2 leading-7 text-muted">{lead}</p>
      </div>
      {action}
    </header>
  );
}

export const DemoBadge = () => (
  <span className="rounded-full bg-warn-soft px-3 py-1 text-xs font-bold text-warn">داده نمایشی</span>
);

export function Meter({ label, used, max }: { label: string; used: number; max: number }) {
  return (
    <div>
      <div className="mb-2 flex justify-between text-sm">
        <span>{label}</span>
        <span className="text-muted">{used} از {max}</span>
      </div>
      <progress aria-label={label} value={used} max={max} className="h-1.5 w-full overflow-hidden rounded-full [&::-moz-progress-bar]:bg-accent-text [&::-webkit-progress-bar]:bg-soft [&::-webkit-progress-value]:bg-accent-text" />
    </div>
  );
}

/** دلیل قفل همیشه متنی گفته می‌شود: ارتقا با «پشتیبانی پلتفرم» فرق دارد. */
export function LockedFeature({ name, reason }: { name: string; reason: string }) {
  return (
    <li className="flex items-center gap-3 py-3 text-muted">
      <Icon name="lock" />
      <span className="text-ink">{name}</span>
      <span className="ms-auto text-sm">{reason}</span>
    </li>
  );
}
