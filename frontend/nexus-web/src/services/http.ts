import type { Session } from "./session";

export class ApiError extends Error {
  constructor(readonly status: number, message: string) {
    super(message);
    this.name = "ApiError";
  }
}

/** پیام فارسی بر پایه کد وضعیت؛ جزئیات داخلی سرور به کاربر نشان داده نمی‌شود. */
function messageFor(status: number): string {
  if (status === 401) return "نشست شما تمام شده است. دوباره وارد شوید.";
  if (status === 403) return "دسترسی لازم برای این کار را ندارید.";
  if (status === 429) return "تعداد درخواست‌ها زیاد است. کمی بعد دوباره تلاش کنید.";
  if (status >= 500) return "خطایی در سرور رخ داد. کمی بعد دوباره تلاش کنید.";
  return "درخواست انجام نشد.";
}

export function createHttp(session: Session, fetcher: typeof fetch = (...a) => fetch(...a)) {
  async function send(path: string, init: RequestInit): Promise<Response> {
    const headers = new Headers(init.headers);
    if (session.token) headers.set("Authorization", `Bearer ${session.token}`);
    return fetcher(path, { ...init, headers, credentials: "include" });
  }

  return async function request(path: string, init: RequestInit = {}): Promise<Response> {
    const used = session.token;
    let response = await send(path, init);
    // 401 یعنی درخواست اجرا نشده؛ یک بار تکرار امن است.
    if (response.status === 401 && used) {
      const fresh = session.token !== used ? session.token : await session.refresh();
      if (fresh) response = await send(path, init);
      else session.set(null);
    }
    if (!response.ok) throw new ApiError(response.status, messageFor(response.status));
    return response;
  };
}
