import { apiClient } from './apiClient';
import type { Tag, MediaItem } from '../types';

/**
 * v1.1 — Llamadas compartidas por VARIAS features (inbox, links y
 * biblioteca las usan las tres). Regla de la arquitectura por features:
 * lo que usan 2+ features "asciende" a lib/ — igual que apiClient.
 */

export async function listTags(): Promise<Tag[]> {
  const { data } = await apiClient.get<Tag[]>('/tags');
  return data;
}

/** RF-F06: editar la descripción re-sincroniza las etiquetas en el backend. */
export async function updateDescription(
  id: number,
  description: string | null
): Promise<MediaItem> {
  const { data } = await apiClient.put<MediaItem>(`/items/${id}/description`, { description });
  return data;
}

/**
 * v1.3 (RF-FP04): obtiene la fecha de publicación de un link bajo demanda.
 * Devuelve el item actualizado y el estado ("fetched"/"no_date"/"failed").
 */
export interface PublishedDateResult {
  item: MediaItem;
  status: 'fetched' | 'no_date' | 'failed';
}

export async function getPublishedDate(id: number): Promise<PublishedDateResult> {
  const { data } = await apiClient.post<PublishedDateResult>(`/items/${id}/published-date`);
  return data;
}

/**
 * PRD link→video (RF-L04): sube el archivo elegido junto con la
 * clasificación en UNA sola petición multipart/form-data. Hasta este
 * momento no se había tocado ni el disco ni la BD: si el usuario cancela
 * antes, el link queda intacto (caso borde del PRD).
 * FormData es la forma estándar del navegador de armar un formulario con
 * archivos; axios detecta el tipo y arma el multipart automáticamente.
 */
export async function convertToVideo(
  id: number,
  file: File,
  categoryId: number,
  stars: number | null,
  description: string | null
): Promise<MediaItem> {
  const fd = new FormData();
  fd.append('file', file);
  fd.append('categoryId', String(categoryId));
  if (stars !== null) fd.append('stars', String(stars));
  if (description) fd.append('description', description);

  const { data } = await apiClient.post<MediaItem>(`/items/${id}/convert-to-video`, fd);
  return data;
}
