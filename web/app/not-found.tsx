import Link from "next/link";

export default function NotFound() {
  return (
    <main className="flex min-h-screen flex-col items-center justify-center gap-3 px-4 text-center">
      <p className="num text-5xl font-medium text-fg-faint">404</p>
      <p className="text-sm text-fg-muted">Esta página no existe.</p>
      <Link href="/" className="btn-ghost mt-2">Volver al panorama</Link>
    </main>
  );
}
