"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { api } from "@/lib/api";
import { isDemo, setToken } from "@/lib/auth";
import { Logo } from "@/components/Logo";

export default function LoginPage() {
  const router = useRouter();
  const [username, setUsername] = useState("admin");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (isDemo) router.replace("/");
  }, [router]);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    setLoading(true);
    setError(null);
    try {
      const res = await api.login(username, password);
      setToken(res.token);
      router.replace("/");
    } catch (err) {
      setError(err instanceof Error && err.message !== "Invalid credentials" ? err.message : "Usuario o contraseña incorrectos.");
    } finally {
      setLoading(false);
    }
  };

  return (
    <main className="flex min-h-screen items-center justify-center px-4">
      <form onSubmit={submit} className="card w-full max-w-sm animate-rise p-6 sm:p-8">
        <Logo className="text-lg" />
        <h1 className="mt-6 text-lg font-semibold tracking-tight">Iniciar sesión</h1>
        <p className="mt-1 text-sm text-fg-muted">Panel de monitoreo de tus sitios.</p>
        <div className="mt-6 space-y-4">
          <div>
            <label className="label" htmlFor="user">Usuario</label>
            <input id="user" className="input" autoComplete="username" value={username} onChange={(e) => setUsername(e.target.value)} required />
          </div>
          <div>
            <label className="label" htmlFor="pass">Contraseña</label>
            <input id="pass" type="password" className="input" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} required />
          </div>
          {error && <p className="text-sm text-down" role="alert">{error}</p>}
          <button className="btn-primary w-full" disabled={loading}>{loading ? "Ingresando…" : "Ingresar"}</button>
        </div>
      </form>
    </main>
  );
}
