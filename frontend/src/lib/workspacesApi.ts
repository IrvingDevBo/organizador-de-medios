import { apiClient } from './apiClient';

/**
 * v1.5 — Cliente del PRD "Espacios de trabajo". Endpoints anónimos a
 * propósito: el login necesita listar y activar espacios ANTES de que
 * exista un token (flujo: elegir espacio → credenciales → entrar).
 */

export interface Workspace {
  name: string;
  file: string;
  isActive: boolean;
}

export interface WorkspacesInfo {
  active: string;
  workspaces: Workspace[];
}

export async function listWorkspaces(): Promise<WorkspacesInfo> {
  const { data } = await apiClient.get<WorkspacesInfo>('/workspaces');
  return data;
}

/** Crea el espacio (BD nueva con migraciones) y lo deja activo. */
export async function createWorkspace(name: string): Promise<WorkspacesInfo> {
  const { data } = await apiClient.post<WorkspacesInfo>('/workspaces', { name });
  return data;
}

/** Activa otro espacio: las siguientes peticiones van a SU base de datos. */
export async function activateWorkspace(name: string): Promise<WorkspacesInfo> {
  const { data } = await apiClient.post<WorkspacesInfo>('/workspaces/activate', { name });
  return data;
}

export async function renameWorkspace(name: string, newName: string): Promise<WorkspacesInfo> {
  const { data } = await apiClient.put<WorkspacesInfo>(`/workspaces/${encodeURIComponent(name)}`, { newName });
  return data;
}

/** Quita de la lista SIN borrar el .db ni las carpetas. */
export async function removeWorkspace(name: string): Promise<WorkspacesInfo> {
  const { data } = await apiClient.delete<WorkspacesInfo>(`/workspaces/${encodeURIComponent(name)}`);
  return data;
}
