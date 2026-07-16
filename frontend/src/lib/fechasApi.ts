import { apiClient } from './apiClient';

/**
 * v1.3 — Cliente del lote de fechas (PRD "Fecha de publicación", RF-FP05).
 * Mismo patrón iniciar + polling que la descarga directa.
 */

export interface EstadoActualizacionFechas {
  fase: 'procesando' | 'completado' | 'cancelado';
  total: number;
  procesados: number;
  conFecha: number;
  sinFecha: number;
  fallidos: number;
  mensaje: string | null;
}

export async function iniciarActualizacion(): Promise<void> {
  await apiClient.post('/fechas/actualizar');
}

/** null = nunca corrió (el backend responde 204). */
export async function obtenerEstado(): Promise<EstadoActualizacionFechas | null> {
  const res = await apiClient.get<EstadoActualizacionFechas>('/fechas/actual');
  return res.status === 204 ? null : res.data;
}

export async function cancelarActualizacion(): Promise<void> {
  await apiClient.post('/fechas/cancelar');
}
