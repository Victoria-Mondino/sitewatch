import { describe, expect, it } from "vitest";
import { mockApi, prng } from "@/lib/mock";

describe("demo data", () => {
  it("prng is deterministic", () => {
    const a = prng(42), b = prng(42);
    expect([a(), a(), a()]).toEqual([b(), b(), b()]);
  });

  it("dashboard has realistic shape", async () => {
    const d = await mockApi.dashboard();
    expect(d.totalSites).toBeGreaterThanOrEqual(6);
    expect(d.uptimeDaily).toHaveLength(90);
    expect(d.responseTimes).toHaveLength(96);
    expect(d.sitesDown).toBe(1);
    expect(d.sslExpiringSoon).toBe(1);
    expect(d.avgUptime30d).toBeGreaterThan(99);
    expect(d.avgUptime30d).toBeLessThanOrEqual(100);
  });

  it("supports CRUD in memory", async () => {
    const created = await mockApi.create({ name: "Nuevo", url: "https://nuevo.example", clientName: "Cliente X", checkIntervalMinutes: 5, tags: ["a"], isActive: true });
    expect(created.summary.name).toBe("Nuevo");
    expect(created.summary.uptime24h).toBe(100);
    await mockApi.update(created.summary.id, { name: "Renombrado", url: "https://nuevo.example", clientName: "Cliente X", checkIntervalMinutes: 15, tags: [], isActive: true });
    expect((await mockApi.site(created.summary.id)).summary.name).toBe("Renombrado");
    await mockApi.remove(created.summary.id);
    await expect(mockApi.site(created.summary.id)).rejects.toThrow();
  });

  it("public status reflects an ongoing outage", async () => {
    const page = await mockApi.publicStatus("aurora-deco");
    expect(page.overallStatus).toBe("partial_outage");
    expect(page.sites).toHaveLength(2);
    await expect(mockApi.publicStatus("nope")).rejects.toThrow();
  });
});
