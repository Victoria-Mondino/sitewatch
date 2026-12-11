// Copies the embeddable badge into /public so the dashboard (and Vercel) serves it at /sitewatch-badge.js
import { copyFileSync, existsSync } from "node:fs";

const src = new URL("../../widget/sitewatch-badge.js", import.meta.url);
const dest = new URL("../public/sitewatch-badge.js", import.meta.url);
if (existsSync(src)) {
  copyFileSync(src, dest);
  console.log("widget copied to public/");
}
