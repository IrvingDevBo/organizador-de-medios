import { apiClient } from '../../lib/apiClient';
import type { MediaItem } from '../../types';

export interface FiltrosBiblioteca {
  categoriaId?: number;
  estrellasMin?: number;
  tipo?: string;
  q?: string;
}

export async function buscar(filtros: FiltrosBiblioteca): Promise<MediaItem[]> {
  // axios serializa "params" a query string y omite los undefined
  const { data } = await apiClient.get<MediaItem[]>('/biblioteca', { params: filtros });
  return data;
}

export async function reclasificar(
  id: number,
  categoriaId: number,
  estrellas: number | null
): Promise<MediaItem> {
  const { data } = await apiClient.post<MediaItem>(`/items/${id}/clasificar`, { categoriaId, estrellas });
  return data;
}

export async function cambiarEstrellas(id: number, estrellas: number | null): Promise<MediaItem> {
  const { data } = await apiClient.put<MediaItem>(`/items/${id}/estrellas`, { estrellas });
  return data;
}

export async function eliminar(id: number): Promise<void> {
  await apiClient.delete(`/items/${id}`);
}

export async function abrirUbicacion(id: number): Promise<void> {
  await apiClient.post(`/items/${id}/abrir-ubicacion`);
}
