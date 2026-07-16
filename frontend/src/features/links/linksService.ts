import { apiClient } from '../../lib/apiClient';
import type { MediaItem } from '../../types';

/**
 * v1.2 (PRD duplicados): el resumen ahora desglosa los omitidos y trae la
 * lista detallada, con el id del elemento cuando ya está clasificado (para
 * el enlace directo a la biblioteca, RF-DUP08).
 */
export interface LinkOmitido {
  url: string;
  motivo: 'inbox' | 'pendiente' | 'clasificado';
  itemId: number;
}

export interface ResultadoIngreso {
  agregados: number;
  duplicados: number;
  urls: string[];
  omitidosSinClasificar: number;
  omitidosClasificados: number;
  omitidos: LinkOmitido[];
}

export async function ingresar(texto: string): Promise<ResultadoIngreso> {
  const { data } = await apiClient.post<ResultadoIngreso>('/links', { texto });
  return data;
}

// ─── v1.2: limpieza de duplicados (RF-DUP05/06) ───

export interface DuplicadosPreview {
  grupos: number;
  aEliminar: number;
}

export interface LimpiezaDuplicados {
  grupos: number;
  eliminados: number;
  datosTrasladados: number;
}

export async function contarDuplicados(): Promise<DuplicadosPreview> {
  const { data } = await apiClient.get<DuplicadosPreview>('/links/duplicados');
  return data;
}

export async function eliminarDuplicados(): Promise<LimpiezaDuplicados> {
  const { data } = await apiClient.post<LimpiezaDuplicados>('/links/eliminar-duplicados');
  return data;
}

export async function listarPendientes(): Promise<MediaItem[]> {
  const { data } = await apiClient.get<MediaItem[]>('/links/pendientes');
  return data;
}

export async function clasificar(
  id: number,
  categoriaId: number,
  estrellas: number | null,
  descripcion: string | null = null // v1.1
): Promise<MediaItem> {
  const { data } = await apiClient.post<MediaItem>(`/items/${id}/clasificar`, {
    categoriaId,
    estrellas,
    descripcion,
  });
  return data;
}

export async function eliminar(id: number): Promise<void> {
  await apiClient.delete(`/items/${id}`);
}
