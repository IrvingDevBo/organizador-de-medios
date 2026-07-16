import { apiClient } from '../../lib/apiClient';
import type { MediaItem } from '../../types';

/**
 * v1.2 (PRD duplicados): el resumen ahora desglosa los omitidos y trae la
 * lista detallada, con el id del elemento cuando ya está clasificado (para
 * el enlace directo a la biblioteca, RF-DUP08).
 */
export interface SkippedLink {
  url: string;
  /** "batch" = repetido dentro del mismo lote pegado. */
  reason: 'inbox' | 'pending' | 'classified' | 'batch';
  itemId: number;
}

export interface AddLinksResult {
  added: number;
  duplicates: number;
  urls: string[];
  skippedUnclassified: number;
  skippedClassified: number;
  skipped: SkippedLink[];
}

export async function addLinks(text: string): Promise<AddLinksResult> {
  const { data } = await apiClient.post<AddLinksResult>('/links', { text });
  return data;
}

// ─── v1.2: limpieza de duplicados (RF-DUP05/06) ───

export interface DuplicatesPreview {
  groups: number;
  toRemove: number;
}

export interface DuplicatesCleanup {
  groups: number;
  removed: number;
  dataMoved: number;
}

export async function countDuplicates(): Promise<DuplicatesPreview> {
  const { data } = await apiClient.get<DuplicatesPreview>('/links/duplicates');
  return data;
}

export async function removeDuplicates(): Promise<DuplicatesCleanup> {
  const { data } = await apiClient.post<DuplicatesCleanup>('/links/remove-duplicates');
  return data;
}

export async function listPending(): Promise<MediaItem[]> {
  const { data } = await apiClient.get<MediaItem[]>('/links/pending');
  return data;
}

export async function classify(
  id: number,
  categoryId: number,
  stars: number | null,
  description: string | null = null // v1.1
): Promise<MediaItem> {
  const { data } = await apiClient.post<MediaItem>(`/items/${id}/classify`, {
    categoryId,
    stars,
    description,
  });
  return data;
}

export async function remove(id: number): Promise<void> {
  await apiClient.delete(`/items/${id}`);
}
