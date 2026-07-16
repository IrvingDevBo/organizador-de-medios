import { apiClient } from '../../lib/apiClient';
import type { MediaItem } from '../../types';

export async function scan(): Promise<MediaItem[]> {
  const { data } = await apiClient.get<MediaItem[]>('/inbox');
  return data;
}

export async function classify(
  id: number,
  categoryId: number,
  stars: number | null,
  description: string | null = null // v1.1: descripción con hashtags (PRD formato)
): Promise<MediaItem> {
  const { data } = await apiClient.post<MediaItem>(`/items/${id}/classify`, {
    categoryId,
    stars,
    description,
  });
  return data;
}

export async function markPending(id: number): Promise<MediaItem> {
  const { data } = await apiClient.post<MediaItem>(`/items/${id}/pending`);
  return data;
}

export async function remove(id: number): Promise<void> {
  await apiClient.delete(`/items/${id}`);
}
