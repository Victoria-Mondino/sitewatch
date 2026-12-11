// Copies the embeddable badge into /public so the dashboard (and Vercel) serves it at /sitewatch-badge.js
import { copyFileSync, existsSync, mkdirSync } from "node:fs";

const src = new URL("../../widget/sitewatch-badge.js", import.meta.url);
const publicDir = new URL("../public/", import.meta.url);
if (existsSync(src)) {
  // public/ may not exist in a fresh clone (git doesn't track empty folders)
  mkdirSync(publicDir, { recursive: true });
  copyFileSync(src, new URL("sitewatch-badge.js", publicDir));
  console.log("widget copied to public/");
}
