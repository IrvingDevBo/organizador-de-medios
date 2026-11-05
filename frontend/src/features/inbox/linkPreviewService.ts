import { apiClient } from '../../lib/apiClient';

/**
 * v1.11 — PRD "Previsualización de links" (sub-fase C).
 *
 * Tipos espejo de LinkPreviewDto. Viven en la carpeta de la feature (y no en
 * types.ts) porque solo el inbox previsualiza links: la convención del
 * proyecto es que lo transversal va arriba y lo de una feature se queda en
 * su carpeta.
 */

/** Badge que ve el usuario: ✅ · ⛔ · ⛔ con sesión · ❓ */
export type LinkAvailability = 'available' | 'unavailable' | 'login_required' | 'unknown';

/** De dónde salieron los metadatos (yt-dlp da duración y canal; Open Graph, no). */
export type LinkPreviewSource = 'ytdlp' | 'opengraph' | 'none';

export interface LinkPreview {
  availability: LinkAvailability;
  /** Nombre de DownloadErrorType (PrivateOrDeleted, LoginRequired…) o null. */
  unavailableReason: string | null;
  source: LinkPreviewSource;
  title: string | null;
  thumbnailUrl: string | null;
  durationSeconds: number | null;
  channel: string | null;
}

/**
 * El `signal` es un AbortSignal: permite CANCELAR la petición si el usuario
 * avanza a otro item antes de que llegue la respuesta (la consulta tarda
 * 2–5 s y el inbox se recorre rápido). Sin él, el backend seguiría
 * consultando sitios que ya nadie está mirando.
 */
export async function getPreview(id: number, signal: AbortSignal): Promise<LinkPreview> {
  const { data } = await apiClient.get<LinkPreview>(`/links/${id}/preview`, { signal });
  return data;
}
