"use client";

import { useEffect, useRef, useState } from "react";
import { X } from "lucide-react";
import { ApiError, api } from "@/lib/api";
import type { SiteInput, SiteSummary } from "@/lib/types";
import { validateSite } from "@/lib/validation";

const intervals = [1, 5, 15] as const;

export function SiteFormModal({ site, onClose, onSaved }: { site?: SiteSummary; onClose: () => void; onSaved: () => void }) {
  const [values, setValues] = useState<SiteInput>({
    name: site?.name ?? "",
    url: site?.url ?? "https://",
    clientName: site?.clientName ?? "",
    checkIntervalMinutes: (site?.checkIntervalMinutes as 1 | 5 | 15) ?? 5,
    tags: site?.tags ?? [],
    isActive: site?.isActive ?? true,
  });
  const [tagText, setTagText] = useState(values.tags.join(", "));
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [saving, setSaving] = useState(false);
  const first = useRef<HTMLInputElement>(null);

  useEffect(() => {
    first.current?.focus();
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    const input = { ...values, tags: tagText.split(",").map((t) => t.trim()).filter(Boolean) };
    const found = validateSite(input);
    setErrors(found);
    if (Object.keys(found).length) return;
    setSaving(true);
    try {
      if (site) await api.updateSite(site.id, input);
      else await api.createSite(input);
      onSaved();
    } catch (err) {
      if (err instanceof ApiError && err.errors) {
        setErrors(Object.fromEntries(Object.entries(err.errors).map(([k, v]) => [k.charAt(0).toLowerCase() + k.slice(1), v[0]])));
      } else setErrors({ form: err instanceof Error ? err.message : "No se pudo guardar." });
    } finally {
      setSaving(false);
    }
  };

  const field = (key: keyof SiteInput) => ({
    value: values[key] as string,
    onChange: (e: React.ChangeEvent<HTMLInputElement>) => setValues((v) => ({ ...v, [key]: e.target.value })),
    "aria-invalid": !!errors[key],
  });

  return (
    <div className="fixed inset-0 z-50 flex items-end justify-center bg-black/60 p-0 backdrop-blur-sm sm:items-center sm:p-4" onMouseDown={onClose}>
      <form
        onSubmit={submit}
        onMouseDown={(e) => e.stopPropagation()}
        className="card w-full max-w-md animate-rise rounded-b-none sm:rounded-xl"
        role="dialog"
        aria-modal="true"
        aria-labelledby="site-form-title"
      >
        <header className="flex items-center justify-between border-b border-line px-5 py-3.5">
          <h2 id="site-form-title" className="text-sm font-medium">{site ? "Editar sitio" : "Agregar sitio"}</h2>
          <button type="button" onClick={onClose} className="rounded p-1 text-fg-muted hover:text-fg" aria-label="Cerrar"><X size={16} /></button>
        </header>
        <div className="space-y-4 px-5 py-5">
          <div>
            <label className="label" htmlFor="f-name">Nombre</label>
            <input id="f-name" ref={first} className="input" placeholder="Tienda online" {...field("name")} />
            {errors.name && <p className="mt-1 text-xs text-down">{errors.name}</p>}
          </div>
          <div>
            <label className="label" htmlFor="f-url">URL</label>
            <input id="f-url" className="input num" inputMode="url" {...field("url")} />
            {errors.url && <p className="mt-1 text-xs text-down">{errors.url}</p>}
          </div>
          <div>
            <label className="label" htmlFor="f-client">Cliente</label>
            <input id="f-client" className="input" placeholder="Estudio Pampa" {...field("clientName")} />
            {errors.clientName && <p className="mt-1 text-xs text-down">{errors.clientName}</p>}
          </div>
          <fieldset>
            <legend className="label">Chequear cada</legend>
            <div className="grid grid-cols-3 gap-2">
              {intervals.map((m) => (
                <button
                  key={m} type="button" aria-pressed={values.checkIntervalMinutes === m}
                  onClick={() => setValues((v) => ({ ...v, checkIntervalMinutes: m }))}
                  className={`rounded-lg border px-3 py-2 text-sm transition-colors ${values.checkIntervalMinutes === m ? "border-brand bg-brand-soft text-fg" : "border-line text-fg-muted hover:bg-surface-hover"}`}
                >
                  <span className="num">{m}</span> min
                </button>
              ))}
            </div>
          </fieldset>
          <div>
            <label className="label" htmlFor="f-tags">Etiquetas <span className="text-fg-faint">(separadas por coma)</span></label>
            <input id="f-tags" className="input" placeholder="ecommerce, wordpress" value={tagText} onChange={(e) => setTagText(e.target.value)} />
            {errors.tags && <p className="mt-1 text-xs text-down">{errors.tags}</p>}
          </div>
          <label className="flex cursor-pointer items-center gap-2.5 text-sm">
            <input type="checkbox" className="h-4 w-4 accent-[#8B9DFF]" checked={values.isActive} onChange={(e) => setValues((v) => ({ ...v, isActive: e.target.checked }))} />
            Monitoreo activo
          </label>
          {errors.form && <p className="text-sm text-down">{errors.form}</p>}
        </div>
        <footer className="flex justify-end gap-2 border-t border-line px-5 py-3.5">
          <button type="button" className="btn-ghost" onClick={onClose}>Cancelar</button>
          <button type="submit" className="btn-primary" disabled={saving}>{saving ? "Guardando…" : site ? "Guardar cambios" : "Agregar sitio"}</button>
        </footer>
      </form>
    </div>
  );
}
