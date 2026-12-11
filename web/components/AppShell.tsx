"use client";

import Link from "next/link";
import { usePathname, useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import clsx from "clsx";
import { LogOut } from "lucide-react";
import { getToken, isDemo, setToken } from "@/lib/auth";
import { Logo } from "./Logo";

const nav = [
  { href: "/", label: "Panorama" },
  { href: "/sites", label: "Sitios" },
  { href: "/status-pages", label: "Páginas de estado" },
];

export function AppShell({ children }: { children: React.ReactNode }) {
  const pathname = usePathname();
  const router = useRouter();
  const [ready, setReady] = useState(isDemo);

  // Simple client-side guard; the API enforces auth on every request anyway
  useEffect(() => {
    if (isDemo) return;
    if (!getToken()) router.replace("/login");
    else setReady(true);
  }, [router]);

  const logout = () => {
    setToken(null);
    router.replace("/login");
  };

  const active = (href: string) => (href === "/" ? pathname === "/" : pathname.startsWith(href));

  return (
    <div className="min-h-screen">
      <header className="sticky top-0 z-40 border-b border-line bg-ink/80 backdrop-blur-md">
        <div className="mx-auto flex max-w-7xl flex-wrap items-center gap-x-6 px-4 sm:h-14 sm:flex-nowrap sm:px-6">
          <Link href="/" aria-label="SiteWatch, inicio" className="flex h-14 items-center"><Logo /></Link>
          <nav className="-mx-2 order-last flex w-full min-w-0 gap-1 overflow-x-auto pb-2 text-sm [scrollbar-width:none] sm:order-none sm:mx-0 sm:w-auto sm:flex-1 sm:pb-0">
            {nav.map((n) => (
              <Link
                key={n.href}
                href={n.href}
                className={clsx("whitespace-nowrap rounded-md px-2.5 py-1.5 transition-colors", active(n.href) ? "bg-surface-hover text-fg" : "text-fg-muted hover:text-fg")}
              >
                {n.label}
              </Link>
            ))}
          </nav>
          {isDemo ? (
            <span className="ml-auto rounded-full border border-brand/30 bg-brand-soft px-2.5 py-1 text-[11px] font-medium text-brand sm:inline">Demo<span className="hidden sm:inline"> · datos simulados</span></span>
          ) : (
            <button onClick={logout} className="ml-auto flex items-center gap-1.5 text-sm text-fg-muted hover:text-fg"><LogOut size={14} /><span className="hidden sm:inline">Salir</span></button>
          )}
        </div>
      </header>
      <main className="mx-auto max-w-7xl px-4 py-6 sm:px-6 sm:py-8">{ready ? children : null}</main>
    </div>
  );
}
