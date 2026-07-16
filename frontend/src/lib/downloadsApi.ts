import { apiClient } from './apiClient';
import type { MediaItem } from '../types';

/**
 * v1.2 — Cliente del PRD "Descarga directa". Patrón iniciar + polling:
 * POST inicia (el backend responde al instante), GET /current se consulta
 * periódicamente para pintar el progreso, POST /cancel aborta.
 */

export interface DownloadEngine {
  available: boolean;
  message: string | null;
}

export interface DownloadStatus {
  itemId: number;
  phase: 'downloading' | 'saving' | 'success' | 'error';
  percent: number;
  message: string | null;
  reason: string | null;
  errorType: string | null;
  result: MediaItem | null;
}

export async function getEngine(): Promise<DownloadEngine> {
  const { data } = await apiClient.get<DownloadEngine>('/downloads/engine');
  return data;
}

export async function startDownload(
  itemId: number,
  categoryId: number,
  stars: number | null,
  description: string | null
): Promise<void> {
  await apiClient.post('/downloads', { itemId, categoryId, stars, description });
}

/** null = no hay descarga (el backend responde 204). */
export async function getStatus(): Promise<DownloadStatus | null> {
  const res = await apiClient.get<DownloadStatus>('/downloads/current');
  return res.status === 204 ? null : res.data;
}

export async function cancelDownload(): Promise<void> {
  await apiClient.post('/downloads/cancel');
}
