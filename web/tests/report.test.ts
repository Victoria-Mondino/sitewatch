import { describe, expect, it } from "vitest";
import { mockApi } from "@/lib/mock";
import { buildRuleBasedReport } from "@/lib/report";
import { validateSite } from "@/lib/validation";

describe("rule-based report", () => {
  it("flags outage, SSL and SEO problems in Spanish", async () => {
    const down = await mockApi.site(7); // Tienda Aurora: down, WP version exposed, weak SEO
    const text = buildRuleBasedReport(down, await mockApi.incidents(7));
    expect(text).toContain("## Resumen");
    expect(text).toContain("caído");
    expect(text).toContain("WordPress");
    expect(text).toContain("meta description");

    const ssl = await mockApi.site(8);
    expect(buildRuleBasedReport(ssl, [])).toContain("vence en 9 días");
  });
});

describe("site validation", () => {
  const ok = { name: "Shop", url: "https://shop.com", clientName: "Acme", checkIntervalMinutes: 5 as const, tags: [], isActive: true };
  it("accepts valid input", () => expect(validateSite(ok)).toEqual({}));
  it("rejects bad url and short names", () => {
    const e = validateSite({ ...ok, url: "ftp://x", name: "a", clientName: "" });
    expect(Object.keys(e).sort()).toEqual(["clientName", "name", "url"]);
  });
});
