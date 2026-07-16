import { useCallback, useEffect, useRef, useState } from 'react';
import { mensajeDeError } from './apiClient';
import * as api from './fechasApi';
import type { EstadoActualizacionFechas } from './fechasApi';

/**
 * v1.3 — Custom hook del lote de fechas (RF-FP05), mismo patrón de POLLING
 * que useDescargaVideo: consulta el estado cada segundo mientras el lote
 * está "procesando", y avisa al padre cuando termina para que recargue la
 * lista. El intervalo solo existe mientras hay lote activo.
 */
export function useActualizacionFechas(onTerminado: () => void) {
  const [estado, setEstado] = useState<EstadoActualizacionFechas | null>(null);
  const [error, setError] = useState('');

  const onTerminadoRef = useRef(onTerminado);
  onTerminadoRef.current = onTerminado;

  // Al montar, ver si ya había un lote en curso (ej. tras refrescar la página)
  useEffect(() => {
    void api.obtenerEstado().then((e) => { if (e?.fase === 'procesando') setEstado(e); });
  }, []);

  const activo = estado?.fase === 'procesando';

  useEffect(() => {
    if (!activo) return;
    const timer = setInterval(async () => {
      try {
        const e = await api.obtenerEstado();
        setEstado(e);
        if (e && e.fase !== 'procesando') onTerminadoRef.current();
      } catch {
        /* siguiente tick reintenta */
      }
    }, 1000);
    return () => clearInterval(timer);
  }, [activo]);

  const iniciar = useCallback(async () => {
    setError('');
    try {
      await api.iniciarActualizacion();
      setEstado({ fase: 'procesando', total: 0, procesados: 0, conFecha: 0, sinFecha: 0, fallidos: 0, mensaje: 'Iniciando…' });
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }, []);

  const cancelar = useCallback(async () => {
    try {
      await api.cancelarActualizacion();
    } catch {
      /* el polling reflejará el estado final */
    }
  }, []);

  const descartar = useCallback(() => setEstado(null), []);

  return { estado, activo, error, iniciar, cancelar, descartar };
}
