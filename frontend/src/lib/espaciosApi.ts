import { apiClient } from './apiClient';

/**
 * v1.5 — Cliente del PRD "Espacios de trabajo". Endpoints anónimos a
 * propósito: el login necesita listar y activar espacios ANTES de que
 * exista un token (flujo: elegir espacio → credenciales → entrar).
 */

export interface Espacio {
  nombre: string;
  archivo: string;
  esActivo: boolean;
}

export interface EspaciosInfo {
  activo: string;
  espacios: Espacio[];
}

export async function listarEspacios(): Promise<EspaciosInfo> {
  const { data } = await apiClient.get<EspaciosInfo>('/espacios');
  return data;
}

/** Crea el espacio (BD nueva con migraciones) y lo deja activo. */
export async function crearEspacio(nombre: string): Promise<EspaciosInfo> {
  const { data } = await apiClient.post<EspaciosInfo>('/espacios', { nombre });
  return data;
}

/** Activa otro espacio: las siguientes peticiones van a SU base de datos. */
export async function activarEspacio(nombre: string): Promise<EspaciosInfo> {
  const { data } = await apiClient.post<EspaciosInfo>('/espacios/activar', { nombre });
  return data;
}

export async function renombrarEspacio(nombre: string, nuevoNombre: string): Promise<EspaciosInfo> {
  const { data } = await apiClient.put<EspaciosInfo>(`/espacios/${encodeURIComponent(nombre)}`, { nuevoNombre });
  return data;
}

/** Quita de la lista SIN borrar el .db ni las carpetas. */
export async function quitarEspacio(nombre: string): Promise<EspaciosInfo> {
  const { data } = await apiClient.delete<EspaciosInfo>(`/espacios/${encodeURIComponent(nombre)}`);
  return data;
}
