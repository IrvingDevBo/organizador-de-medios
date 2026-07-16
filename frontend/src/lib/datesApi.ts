import { apiClient } from './apiClient';

/**
 * v1.3 — Cliente del lote de fechas (PRD "Fecha de publicación", RF-FP05).
 * Mismo patrón iniciar + polling que la descarga directa.
 */

export interface DatesUpdateStatus {
  phase: 'processing' | 'completed' | 'cancelled';
  total: number;
  processed: number;
  withDate: number;
  withoutDate: number;
  failed: number;
  message: string | null;
}

export async function startUpdate(): Promise<void> {
  await apiClient.post('/dates/update');
}

/** null = nunca corrió (el backend responde 204). */
export async function getStatus(): Promise<DatesUpdateStatus | null> {
  const res = await apiClient.get<DatesUpdateStatus>('/dates/current');
  return res.status === 204 ? null : res.data;
}

export async function cancelUpdate(): Promise<void> {
  await apiClient.post('/dates/cancel');
}
