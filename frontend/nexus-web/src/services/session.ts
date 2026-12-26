/** نشست طبق ADR-0003: Access Token فقط در حافظه؛ Refresh در کوکی HttpOnly. */
export type Refresher = () => Promise<string | null>;
export type Lock = <T>(task: () => Promise<T>) => Promise<T>;

// Refresh هم‌زمان دو تب نشست را باطل می‌کند؛ Web Locks تب‌ها را به صف می‌کند.
// در WebView بدون Web Locks فقط همزمانی درون یک تب کنترل می‌شود.
const browserLock: Lock = <T>(task: () => Promise<T>): Promise<T> =>
  globalThis.navigator?.locks
    ? (navigator.locks.request("nexus-refresh", task) as Promise<T>)
    : task();

export function createSession(refresher: Refresher, lock: Lock = browserLock) {
  let token: string | null = null;
  let pending: Promise<string | null> | null = null;
  return {
    get token() { return token; },
    set(value: string | null) { token = value; },
    /** همه درخواست‌های هم‌زمان منتظر یک Refresh می‌مانند. */
    refresh(): Promise<string | null> {
      pending ??= lock(refresher)
        .then((value) => (token = value))
        .finally(() => { pending = null; });
      return pending;
    },
  };
}
export type Session = ReturnType<typeof createSession>;
