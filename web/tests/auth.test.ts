import { describe, expect, it } from "vitest";
import { resolveDemo } from "@/lib/auth";

describe("demo mode resolution", () => {
  it("is on with no configuration (plain Vercel deploy)", () => expect(resolveDemo(undefined, undefined)).toBe(true));
  it("is off when an API URL is configured", () => expect(resolveDemo(undefined, "https://api.example.com")).toBe(false));
  it("respects an explicit flag", () => {
    expect(resolveDemo("true", "https://api.example.com")).toBe(true);
    expect(resolveDemo("false", undefined)).toBe(false);
  });
});
