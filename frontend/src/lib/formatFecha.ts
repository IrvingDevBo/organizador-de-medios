/**
 * v1.3 — Formatea una fecha ISO como "12 mar 2024" en español. Devuelve
 * null si la entrada es null, para que el llamador decida qué mostrar.
 */
export function formatFechaCorta(iso: string | null): string | null {
  if (!iso) return null;
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return null;
  return d.toLocaleDateString('es', { day: 'numeric', month: 'short', year: 'numeric' });
}
