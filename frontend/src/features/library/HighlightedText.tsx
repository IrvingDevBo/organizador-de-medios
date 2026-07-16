import type { ReactNode } from 'react';

/**
 * v1.1 — RF-B09: resalta los términos buscados dentro de un texto.
 * El truco: para que "saltenas" resalte "salteñas", se normaliza el texto
 * carácter por carácter (quitando acentos, 1 a 1 en español), se busca en
 * la versión normalizada y se marcan esos mismos índices en el original.
 */

function normalizeChar(c: string): string {
  return c.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().charAt(0) || c.toLowerCase();
}

function normalize(text: string): string {
  let r = '';
  for (const c of text) r += normalizeChar(c);
  return r;
}

interface Props {
  text: string;
  terms: string[]; // ya normalizados (sin #, minúsculas, sin acentos)
}

export function HighlightedText({ text, terms }: Props) {
  const active = terms.filter((t) => t.length > 0);
  if (active.length === 0) return <>{text}</>;

  const norm = normalize(text);

  // Recolectar todos los rangos [inicio, fin) que coinciden con algún término
  const ranges: [number, number][] = [];
  for (const t of active) {
    let from = 0;
    while (true) {
      const i = norm.indexOf(t, from);
      if (i < 0) break;
      ranges.push([i, i + t.length]);
      from = i + 1;
    }
  }
  if (ranges.length === 0) return <>{text}</>;

  // Fusionar rangos solapados y renderizar <mark> en los tramos marcados
  ranges.sort((a, b) => a[0] - b[0]);
  const merged: [number, number][] = [ranges[0]];
  for (const [start, end] of ranges.slice(1)) {
    const last = merged[merged.length - 1];
    if (start <= last[1]) last[1] = Math.max(last[1], end);
    else merged.push([start, end]);
  }

  const parts: ReactNode[] = [];
  let pos = 0;
  merged.forEach(([start, end], idx) => {
    if (start > pos) parts.push(text.slice(pos, start));
    parts.push(
      <mark key={idx} style={{ background: 'rgba(255, 204, 77, 0.35)', color: 'inherit', borderRadius: 2 }}>
        {text.slice(start, end)}
      </mark>
    );
    pos = end;
  });
  if (pos < text.length) parts.push(text.slice(pos));

  return <>{parts}</>;
}
