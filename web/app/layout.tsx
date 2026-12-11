import type { Metadata, Viewport } from "next";
import { GeistSans } from "geist/font/sans";
import { GeistMono } from "geist/font/mono";
import "./globals.css";

export const metadata: Metadata = {
  title: { default: "SiteWatch", template: "%s · SiteWatch" },
  description: "Monitoreo de sitios web para agencias y freelancers: uptime, SSL, SEO e informes con IA.",
};

export const viewport: Viewport = { themeColor: "#0A0B0E" };

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="es" className={`${GeistSans.variable} ${GeistMono.variable}`}>
      <body className="min-h-screen font-sans">{children}</body>
    </html>
  );
}
