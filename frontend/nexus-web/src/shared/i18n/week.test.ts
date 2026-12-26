import { describe, expect, it } from "vitest";
import { weekOf } from "./week";

describe("weekOf", () => {
  it("starts on Saturday and marks today in Tehran", () => {
    const week = weekOf(new Date("2026-12-24T09:00:00Z"), "Asia/Tehran");
    expect(week[0]?.weekday).toBe("شنبه");
    expect(week.findIndex((d) => d.isToday)).toBe(5);
    expect(week[5]?.day).toBe("3");
  });
  it("rolls to the new week at Tehran midnight", () => {
    const week = weekOf(new Date("2026-12-25T21:00:00Z"), "Asia/Tehran");
    expect(week.findIndex((d) => d.isToday)).toBe(0);
  });
});
