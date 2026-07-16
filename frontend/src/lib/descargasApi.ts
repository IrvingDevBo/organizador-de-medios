import { apiClient } from './apiClient';
import type { MediaItem } from '../types';

/**
 * v1.2 — Cliente del PRD "Descarga directa". Patrón iniciar + polling:
 * POST inicia (el backend responde al instante), GET /actual se consulta
 * periódicamente para pintar el progreso, POST /cancelar aborta.
 */

export interface MotorDescarga {
  disponible: boolean;
  mensaje: string | null;
}

export interface EstadoDescarga {
  itemId: number;
  fase: 'descargando' | 'guardando' | 'exito' | 'error';
  porcentaje: number;
  mensaje: string | null;
  motivo: string | null;
  tipoError: string | null;
  resultado: MediaItem | null;
}

export async function obtenerMotor(): Promise<MotorDescarga> {
  const { data } = await apiClient.get<MotorDescarga>('/descargas/motor');
  return data;
}

export async function iniciarDescarga(
  itemId: number,
  categoriaId: number,
  estrellas: number | null,
  descripcion: string | null
): Promise<void> {
  await apiClient.post('/descargas', { itemId, categoriaId, estrellas, descripcion });
}

/** null = no hay descarga (el backend responde 204). */
export async function obtenerEstado(): Promise<EstadoDescarga | null> {
  const res = await apiClient.get<EstadoDescarga>('/descargas/actual');
  return res.status === 204 ? null : res.data;
}

export async function cancelarDescarga(): Promise<void> {
  await apiClient.post('/descargas/cancelar');
}
