import { apiClient } from '../../lib/apiClient';
import type { MediaItem } from '../../types';

export interface LibraryFilters {
  categoryId?: number;
  minStars?: number;
  type?: string;
  q?: string;
}

export async function search(filters: LibraryFilters): Promise<MediaItem[]> {
  // axios serializa "params" a query string y omite los undefined
  const { data } = await apiClient.get<MediaItem[]>('/library', { params: filters });
  return data;
}

export async function reclassify(
  id: number,
  categoryId: number,
  stars: number | null
): Promise<MediaItem> {
  const { data } = await apiClient.post<MediaItem>(`/items/${id}/classify`, { categoryId, stars });
  return data;
}

export async function changeStars(id: number, stars: number | null): Promise<MediaItem> {
  const { data } = await apiClient.put<MediaItem>(`/items/${id}/stars`, { stars });
  return data;
}

export async function remove(id: number): Promise<void> {
  await apiClient.delete(`/items/${id}`);
}

export async function openLocation(id: number): Promise<void> {
  await apiClient.post(`/items/${id}/open-location`);
}
