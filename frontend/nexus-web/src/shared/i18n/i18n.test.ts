import { describe, expect, it } from "vitest";
import { formatJalali } from "./date";
import { toLatinDigits } from "./digits";

describe("toLatinDigits", () => {
  it("normalizes Persian and Arabic digits", () => {
    expect(toLatinDigits("۰۹۱۲ ٣٤٥ 67")).toBe("0912 345 67");
    expect(toLatinDigits("۰۱۲۳۴۵۶۷۸۹٠١٢٣٤٥٦٧٨٩")).toBe("01234567890123456789");
  });
});

describe("formatJalali", () => {
  it("uses the Persian calendar with Latin digits", () => {
    const text = formatJalali(new Date("2026-03-21T12:00:00Z"), "UTC");
    expect(text).toContain("فروردین");
    expect(text).toContain("1405");
    expect(text).not.toMatch(/[۰-۹]/);
  });

  it("respects the time zone at a day boundary", () => {
    const instant = new Date("2026-03-20T22:00:00Z");
    expect(formatJalali(instant, "Asia/Tehran")).toContain("1405");
    expect(formatJalali(instant, "UTC")).toContain("1404");
  });
});
