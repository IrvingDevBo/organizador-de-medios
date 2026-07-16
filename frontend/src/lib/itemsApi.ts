import { apiClient } from './apiClient';
import type { Etiqueta, MediaItem } from '../types';

/**
 * v1.1 — Llamadas compartidas por VARIAS features (inbox, links y
 * biblioteca las usan las tres). Regla de la arquitectura por features:
 * lo que usan 2+ features "asciende" a lib/ — igual que apiClient.
 */

export async function listarEtiquetas(): Promise<Etiqueta[]> {
  const { data } = await apiClient.get<Etiqueta[]>('/etiquetas');
  return data;
}

/** RF-F06: editar la descripción re-sincroniza las etiquetas en el backend. */
export async function actualizarDescripcion(
  id: number,
  descripcion: string | null
): Promise<MediaItem> {
  const { data } = await apiClient.put<MediaItem>(`/items/${id}/descripcion`, { descripcion });
  return data;
}

/**
 * v1.3 (RF-FP04): obtiene la fecha de publicación de un link bajo demanda.
 * Devuelve el item actualizado y el estado ("obtenida"/"sin_fecha"/"fallo").
 */
export interface ResultadoFecha {
  item: MediaItem;
  estado: 'obtenida' | 'sin_fecha' | 'fallo';
}

export async function obtenerFechaPublicacion(id: number): Promise<ResultadoFecha> {
  const { data } = await apiClient.post<ResultadoFecha>(`/items/${id}/fecha-publicacion`);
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
export async function convertirAVideo(
  id: number,
  archivo: File,
  categoriaId: number,
  estrellas: number | null,
  descripcion: string | null
): Promise<MediaItem> {
  const fd = new FormData();
  fd.append('archivo', archivo);
  fd.append('categoriaId', String(categoriaId));
  if (estrellas !== null) fd.append('estrellas', String(estrellas));
  if (descripcion) fd.append('descripcion', descripcion);

  const { data } = await apiClient.post<MediaItem>(`/items/${id}/convertir-a-video`, fd);
  return data;
}
