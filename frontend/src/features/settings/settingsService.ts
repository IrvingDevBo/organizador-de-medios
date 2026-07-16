import { apiClient } from '../../lib/apiClient';

export interface Settings {
  inboxPath: string;
  organizedPath: string;
  configured: boolean;
  /** v1.4: ruta EFECTIVA de la carpeta "Para eliminar" (configurada o default). */
  toDeletePath: string;
}

export async function get(): Promise<Settings> {
  const { data } = await apiClient.get<Settings>('/settings');
  return data;
}

export async function save(
  inboxPath: string,
  organizedPath: string,
  toDeletePath: string | null = null, // v1.4: opcional, vacío = default
  confirmFoldersFromOtherWorkspace = false // v1.5: "continuar de todos modos" (RF-E09)
): Promise<Settings> {
  const { data } = await apiClient.put<Settings>('/settings', {
    inboxPath,
    organizedPath,
    toDeletePath,
    confirmFoldersFromOtherWorkspace,
  });
  return data;
}

// ─── v1.4: carpeta "Para eliminar" (PRD papelera propia) ───

export interface TrashInfo {
  path: string;
  fileCount: number;
}

export async function trashInfo(): Promise<TrashInfo> {
  const { data } = await apiClient.get<TrashInfo>('/trash');
  return data;
}

export async function trashOpen(): Promise<void> {
  await apiClient.post('/trash/open');
}

export async function trashEmpty(): Promise<{ sent: number }> {
  const { data } = await apiClient.post<{ sent: number }>('/trash/empty');
  return data;
}
