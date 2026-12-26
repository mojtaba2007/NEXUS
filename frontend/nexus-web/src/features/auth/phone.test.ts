import { expect, it } from "vitest";
import { normalizeMobile } from "./phone";

it("normalizes Iranian mobile numbers", () => {
  expect(normalizeMobile("+98 912 345 6789")).toBe("09123456789");
  expect(normalizeMobile("۰۹۱۲۳۴۵۶۷۸۹")).toBe("09123456789");
  expect(normalizeMobile("0912345")).toBeNull();
});
