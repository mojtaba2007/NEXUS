export type Platform = "browser" | "eitaa" | "telegram";

/**
 * موقت: انتخاب رنگ با ?platform= برای بازبینی طراحی.
 * تشخیص خودکار همراه Adapterهای SDK (ADR-0010) جایگزین می‌شود.
 */
export function platformFromQuery(search: string): Platform {
  const value = new URLSearchParams(search).get("platform");
  return value === "eitaa" || value === "telegram" ? value : "browser";
}
