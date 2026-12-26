import { describe, expect, it, vi } from "vitest";
import { createHttp } from "./http";
import { createSession, type Lock } from "./session";

const noLock: Lock = (task) => task();
const fakeServer = (valid: string) =>
  vi.fn(async (_: unknown, init?: RequestInit) =>
    new Response(null, { status: new Headers(init?.headers).get("Authorization") === `Bearer ${valid}` ? 200 : 401 }));

describe("http + session", () => {
  it("refreshes once for concurrent 401 responses", async () => {
    const refresher = vi.fn(async () => "new");
    const session = createSession(refresher, noLock);
    session.set("old");
    const request = createHttp(session, fakeServer("new") as typeof fetch);
    const results = await Promise.all([request("/a"), request("/b"), request("/c")]);
    expect(results.map((r) => r.status)).toEqual([200, 200, 200]);
    expect(refresher).toHaveBeenCalledTimes(1);
  });

  it("clears the token and throws when refresh fails", async () => {
    const session = createSession(async () => null, noLock);
    session.set("old");
    const request = createHttp(session, fakeServer("new") as typeof fetch);
    await expect(request("/a")).rejects.toMatchObject({ status: 401 });
    expect(session.token).toBeNull();
  });

  it("does not refresh for anonymous requests", async () => {
    const refresher = vi.fn(async () => "new");
    const request = createHttp(createSession(refresher, noLock), fakeServer("new") as typeof fetch);
    await expect(request("/login")).rejects.toMatchObject({ status: 401 });
    expect(refresher).not.toHaveBeenCalled();
  });
});
