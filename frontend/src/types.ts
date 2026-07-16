/**
 * CONCEPTO: tipos compartidos de TypeScript espejo de los DTOs del backend.
 * POR QUÉ: si la API cambia, se actualiza AQUÍ y el compilador señala todos
 * los componentes afectados. Es el "contrato" tipado del frontend.
 * (Los tipos específicos de cada feature viven dentro de su carpeta;
 * estos son transversales porque los usan inbox, links y biblioteca.)
 */

export type ItemType = 'video' | 'image' | 'link' | 'file';
export type ItemStatus = 'inbox' | 'pending' | 'classified' | 'missing';

export interface MediaItem {
  id: number;
  type: ItemType;
  name: string;
  currentPath: string | null;
  url: string | null;
  categoryId: number | null;
  categoryName: string | null;
  stars: number | null;
  status: ItemStatus;
  addedAt: string;
  classifiedAt: string | null;
  previewable: boolean;
  extension: string | null;
  // v1.1 — PRD formato híbrido + link→video
  description: string | null;
  tags: string[];
  sourceUrl: string | null;
  // v1.3 — fecha de publicación original
  publishedAt: string | null;
  publishedAtChecked: boolean;
}

/** v1.1 — etiqueta global con conteo de uso (RF-F07/RF-B08). */
export interface Tag {
  name: string; // forma normalizada (para búsquedas #nombre)
  display: string; // forma que se muestra
  count: number;
}

export interface Category {
  id: number;
  name: string;
  folder: string;
  itemCount: number;
  icon: string | null; // v1.8: emoji de la categoría (null = 📁 genérico)
}
