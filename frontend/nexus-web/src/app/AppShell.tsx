import { NavLink, Outlet } from "react-router";
import { Icon, type IconName } from "../shared/ui/Icon";
import { formatJalali } from "../shared/i18n/date";

const links: { to: string; label: string; icon: IconName }[] = [
  { to: "/", label: "نمای کلی", icon: "home" },
  { to: "/workspaces", label: "فضاهای کاری", icon: "grid" },
];

export function AppShell() {
  return (
    <div className="min-h-dvh md:flex">
      <nav
        aria-label="منوی اصلی"
        className="fixed inset-x-0 bottom-0 z-10 flex gap-1 border-t border-line bg-surface p-2 pb-[calc(0.5rem+env(safe-area-inset-bottom))] md:static md:w-60 md:shrink-0 md:flex-col md:border-t-0 md:border-e md:p-4"
      >
        <strong dir="ltr" className="mb-6 hidden px-3 text-end text-xl font-extrabold text-accent-text md:block">NEXUS</strong>
        {links.map((link) => (
          <NavLink
            key={link.to}
            to={link.to}
            end={link.to === "/"}
            className={({ isActive }) =>
              `flex min-h-11 flex-1 items-center justify-center gap-3 rounded-xl px-3 md:flex-none md:justify-start ${isActive ? "bg-soft font-bold text-accent-text" : "text-muted hover:bg-soft"}`
            }
          >
            <Icon name={link.icon} />
            {link.label}
          </NavLink>
        ))}
      </nav>
      <main className="min-w-0 flex-1 p-4 pb-24 md:p-8">
        <div className="mx-auto max-w-4xl">
          <p className="mb-4 text-sm text-muted">{formatJalali(new Date(), "Asia/Tehran")}</p>
          <Outlet />
        </div>
      </main>
    </div>
  );
}
