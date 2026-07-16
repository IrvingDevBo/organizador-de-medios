import { useCallback, useEffect, useRef, useState } from 'react';
import { errorMessage } from './apiClient';
import * as api from './datesApi';
import type { DatesUpdateStatus } from './datesApi';

/**
 * v1.3 — Custom hook del lote de fechas (RF-FP05), mismo patrón de POLLING
 * que useVideoDownload: consulta el estado cada segundo mientras el lote
 * está "procesando", y avisa al padre cuando termina para que recargue la
 * lista. El intervalo solo existe mientras hay lote activo.
 */
export function useDatesUpdate(onFinished: () => void) {
  const [status, setStatus] = useState<DatesUpdateStatus | null>(null);
  const [error, setError] = useState('');

  const onFinishedRef = useRef(onFinished);
  onFinishedRef.current = onFinished;

  // Al montar, ver si ya había un lote en curso (ej. tras refrescar la página)
  useEffect(() => {
    void api.getStatus().then((s) => { if (s?.phase === 'processing') setStatus(s); });
  }, []);

  const active = status?.phase === 'processing';

  useEffect(() => {
    if (!active) return;
    const timer = setInterval(async () => {
      try {
        const s = await api.getStatus();
        setStatus(s);
        if (s && s.phase !== 'processing') onFinishedRef.current();
      } catch {
        /* siguiente tick reintenta */
      }
    }, 1000);
    return () => clearInterval(timer);
  }, [active]);

  const start = useCallback(async () => {
    setError('');
    try {
      await api.startUpdate();
      setStatus({ phase: 'processing', total: 0, processed: 0, withDate: 0, withoutDate: 0, failed: 0, message: 'Iniciando…' });
    } catch (err) {
      setError(errorMessage(err));
    }
  }, []);

  const cancel = useCallback(async () => {
    try {
      await api.cancelUpdate();
    } catch {
      /* el polling reflejará el estado final */
    }
  }, []);

  const dismiss = useCallback(() => setStatus(null), []);

  return { status, active, error, start, cancel, dismiss };
}
