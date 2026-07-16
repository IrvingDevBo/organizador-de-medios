import { apiClient } from '../../lib/apiClient';
import type { MediaItem } from '../../types';

export async function escanear(): Promise<MediaItem[]> {
  const { data } = await apiClient.get<MediaItem[]>('/inbox');
  return data;
}

export async function clasificar(
  id: number,
  categoriaId: number,
  estrellas: number | null,
  descripcion: string | null = null // v1.1: descripción con hashtags (PRD formato)
): Promise<MediaItem> {
  const { data } = await apiClient.post<MediaItem>(`/items/${id}/clasificar`, {
    categoriaId,
    estrellas,
    descripcion,
  });
  return data;
}

export async function marcarPendiente(id: number): Promise<MediaItem> {
  const { data } = await apiClient.post<MediaItem>(`/items/${id}/pendiente`);
  return data;
}

export async function eliminar(id: number): Promise<void> {
  await apiClient.delete(`/items/${id}`);
}
