import { expect, it } from "vitest";
import { platformFromQuery } from "./theme";

it("falls back to browser for unknown platforms", () => {
  expect(platformFromQuery("?platform=eitaa")).toBe("eitaa");
  expect(platformFromQuery("?platform=telegram")).toBe("telegram");
  expect(platformFromQuery("?platform=x")).toBe("browser");
  expect(platformFromQuery("")).toBe("browser");
});
