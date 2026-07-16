import type { ReactNode } from 'react';

/**
 * v1.1 — RF-B09: resalta los términos buscados dentro de un texto.
 * El truco: para que "saltenas" resalte "salteñas", se normaliza el texto
 * carácter por carácter (quitando acentos, 1 a 1 en español), se busca en
 * la versión normalizada y se marcan esos mismos índices en el original.
 */

function normalizarChar(c: string): string {
  return c.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().charAt(0) || c.toLowerCase();
}

function normalizar(texto: string): string {
  let r = '';
  for (const c of texto) r += normalizarChar(c);
  return r;
}

interface Props {
  texto: string;
  terminos: string[]; // ya normalizados (sin #, minúsculas, sin acentos)
}

export function TextoResaltado({ texto, terminos }: Props) {
  const activos = terminos.filter((t) => t.length > 0);
  if (activos.length === 0) return <>{texto}</>;

  const norm = normalizar(texto);

  // Recolectar todos los rangos [inicio, fin) que coinciden con algún término
  const rangos: [number, number][] = [];
  for (const t of activos) {
    let desde = 0;
    while (true) {
      const i = norm.indexOf(t, desde);
      if (i < 0) break;
      rangos.push([i, i + t.length]);
      desde = i + 1;
    }
  }
  if (rangos.length === 0) return <>{texto}</>;

  // Fusionar rangos solapados y renderizar <mark> en los tramos marcados
  rangos.sort((a, b) => a[0] - b[0]);
  const fusionados: [number, number][] = [rangos[0]];
  for (const [ini, fin] of rangos.slice(1)) {
    const ultimo = fusionados[fusionados.length - 1];
    if (ini <= ultimo[1]) ultimo[1] = Math.max(ultimo[1], fin);
    else fusionados.push([ini, fin]);
  }

  const partes: ReactNode[] = [];
  let pos = 0;
  fusionados.forEach(([ini, fin], idx) => {
    if (ini > pos) partes.push(texto.slice(pos, ini));
    partes.push(
      <mark key={idx} style={{ background: 'rgba(255, 204, 77, 0.35)', color: 'inherit', borderRadius: 2 }}>
        {texto.slice(ini, fin)}
      </mark>
    );
    pos = fin;
  });
  if (pos < texto.length) partes.push(texto.slice(pos));

  return <>{partes}</>;
}
