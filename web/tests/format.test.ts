import { describe, expect, it } from "vitest";
import { formatDuration, formatMs, formatUptime, hostOf, seoTone, sslTone, timeAgo, uptimeTone } from "@/lib/format";

describe("format", () => {
  it("formats uptime", () => {
    expect(formatUptime(100)).toBe("100%");
    expect(formatUptime(99.9123)).toBe("99.91%");
    expect(formatUptime(null)).toBe("—");
  });

  it("formats milliseconds", () => {
    expect(formatMs(245.4)).toBe("245 ms");
    expect(formatMs(1840)).toBe("1.84 s");
  });

  it("formats durations", () => {
    expect(formatDuration(null)).toBe("en curso");
    expect(formatDuration(42)).toBe("42 s");
    expect(formatDuration(720)).toBe("12 min");
    expect(formatDuration(5400)).toBe("1 h 30 min");
    expect(formatDuration(90_000)).toBe("1 d 1 h");
  });

  it("relative time", () => {
    const now = new Date("2026-01-01T12:00:00Z");
    expect(timeAgo("2026-01-01T11:59:50Z", now)).toBe("recién");
    expect(timeAgo(null, now)).toBe("nunca");
  });

  it("tones", () => {
    expect(uptimeTone(99.99)).toBe("up");
    expect(uptimeTone(98)).toBe("warn");
    expect(uptimeTone(90)).toBe("down");
    expect(sslTone(9)).toBe("warn");
    expect(sslTone(3)).toBe("down");
    expect(seoTone(90)).toBe("up");
  });

  it("extracts host", () => {
    expect(hostOf("https://www.python.org/about")).toBe("python.org");
  });
});
