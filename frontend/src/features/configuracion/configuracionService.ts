import { apiClient } from '../../lib/apiClient';

export interface Configuracion {
  rutaInbox: string;
  rutaOrganizado: string;
  configurado: boolean;
  /** v1.4: ruta EFECTIVA de la carpeta "Para eliminar" (configurada o default). */
  rutaParaEliminar: string;
}

export async function obtener(): Promise<Configuracion> {
  const { data } = await apiClient.get<Configuracion>('/configuracion');
  return data;
}

export async function guardar(
  rutaInbox: string,
  rutaOrganizado: string,
  rutaParaEliminar: string | null = null, // v1.4: opcional, vacío = default
  confirmarCarpetasDeOtroEspacio = false // v1.5: "continuar de todos modos" (RF-E09)
): Promise<Configuracion> {
  const { data } = await apiClient.put<Configuracion>('/configuracion', {
    rutaInbox,
    rutaOrganizado,
    rutaParaEliminar,
    confirmarCarpetasDeOtroEspacio,
  });
  return data;
}

// ─── v1.4: carpeta "Para eliminar" (PRD papelera propia) ───

export interface PapeleraInfo {
  ruta: string;
  cantidadArchivos: number;
}

export async function papeleraInfo(): Promise<PapeleraInfo> {
  const { data } = await apiClient.get<PapeleraInfo>('/papelera');
  return data;
}

export async function papeleraAbrir(): Promise<void> {
  await apiClient.post('/papelera/abrir');
}

export async function papeleraVaciar(): Promise<{ enviados: number }> {
  const { data } = await apiClient.post<{ enviados: number }>('/papelera/vaciar');
  return data;
}
