import { useCallback, useEffect, useRef, useState } from 'react';
import { errorMessage } from './apiClient';
import * as api from './downloadsApi';
import type { DownloadStatus, DownloadEngine } from './downloadsApi';
import type { MediaItem } from '../types';

/**
 * v1.2 — CONCEPTO: custom hook compartido con POLLING.
 * QUÉ: encapsula todo el ciclo del PRD de descarga directa — disponibilidad
 * del motor, iniciar, consultar progreso cada 600 ms mientras hay descarga
 * activa, éxito/error/cancelación — para que InboxPage y LinksPage lo usen
 * idéntico sin duplicar lógica (misma regla que useCategories).
 * El intervalo SOLO existe mientras la fase es activa (el useEffect lo crea
 * y lo destruye según la dependencia): sin descarga no hay peticiones.
 */
export function useVideoDownload(onSuccess: (item: MediaItem) => void) {
  const [engine, setEngine] = useState<DownloadEngine | null>(null);
  const [status, setStatus] = useState<DownloadStatus | null>(null);
  const [startError, setStartError] = useState('');

  // ref: la identidad del callback del padre puede cambiar en cada render;
  // la ref siempre apunta a la última versión sin re-disparar efectos.
  const onSuccessRef = useRef(onSuccess);
  onSuccessRef.current = onSuccess;

  useEffect(() => {
    void api.getEngine().then(setEngine).catch(() => setEngine({ available: false, message: 'No se pudo consultar el motor.' }));
  }, []);

  const active = status?.phase === 'downloading' || status?.phase === 'saving';

  useEffect(() => {
    if (!active) return;
    const timer = setInterval(async () => {
      try {
        const s = await api.getStatus();
        setStatus(s);
        if (s?.phase === 'success' && s.result) {
          onSuccessRef.current(s.result);
          setStatus(null); // volver a reposo tras avisar
        }
      } catch {
        /* siguiente tick reintenta */
      }
    }, 600);
    return () => clearInterval(timer);
  }, [active]);

  const start = useCallback(
    async (itemId: number, categoryId: number, stars: number | null, description: string | null) => {
      setStartError('');
      try {
        await api.startDownload(itemId, categoryId, stars, description);
        setStatus({ itemId, phase: 'downloading', percent: 0, message: 'Descargando…', reason: null, errorType: null, result: null });
      } catch (err) {
        setStartError(errorMessage(err));
      }
    },
    []
  );

  const cancel = useCallback(async () => {
    try {
      await api.cancelDownload();
    } finally {
      setStatus(null); // RF-D08: cancelar deja todo como estaba
    }
  }, []);

  /** Cerrar el aviso de error (el link sigue intacto, PRD 4.4). */
  const clearError = useCallback(() => setStatus(null), []);

  return { engine, status, active, startError, start, cancel, clearError };
}
