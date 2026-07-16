import { useCallback, useEffect, useRef, useState } from 'react';
import { mensajeDeError } from './apiClient';
import * as api from './descargasApi';
import type { EstadoDescarga, MotorDescarga } from './descargasApi';
import type { MediaItem } from '../types';

/**
 * v1.2 — CONCEPTO: custom hook compartido con POLLING.
 * QUÉ: encapsula todo el ciclo del PRD de descarga directa — disponibilidad
 * del motor, iniciar, consultar progreso cada 600 ms mientras hay descarga
 * activa, éxito/error/cancelación — para que InboxPage y LinksPage lo usen
 * idéntico sin duplicar lógica (misma regla que useCategorias).
 * El intervalo SOLO existe mientras la fase es activa (el useEffect lo crea
 * y lo destruye según la dependencia): sin descarga no hay peticiones.
 */
export function useDescargaVideo(onExito: (item: MediaItem) => void) {
  const [motor, setMotor] = useState<MotorDescarga | null>(null);
  const [estado, setEstado] = useState<EstadoDescarga | null>(null);
  const [errorInicio, setErrorInicio] = useState('');

  // ref: la identidad del callback del padre puede cambiar en cada render;
  // la ref siempre apunta a la última versión sin re-disparar efectos.
  const onExitoRef = useRef(onExito);
  onExitoRef.current = onExito;

  useEffect(() => {
    void api.obtenerMotor().then(setMotor).catch(() => setMotor({ disponible: false, mensaje: 'No se pudo consultar el motor.' }));
  }, []);

  const activa = estado?.fase === 'descargando' || estado?.fase === 'guardando';

  useEffect(() => {
    if (!activa) return;
    const timer = setInterval(async () => {
      try {
        const e = await api.obtenerEstado();
        setEstado(e);
        if (e?.fase === 'exito' && e.resultado) {
          onExitoRef.current(e.resultado);
          setEstado(null); // volver a reposo tras avisar
        }
      } catch {
        /* siguiente tick reintenta */
      }
    }, 600);
    return () => clearInterval(timer);
  }, [activa]);

  const iniciar = useCallback(
    async (itemId: number, categoriaId: number, estrellas: number | null, descripcion: string | null) => {
      setErrorInicio('');
      try {
        await api.iniciarDescarga(itemId, categoriaId, estrellas, descripcion);
        setEstado({ itemId, fase: 'descargando', porcentaje: 0, mensaje: 'Descargando…', motivo: null, tipoError: null, resultado: null });
      } catch (err) {
        setErrorInicio(mensajeDeError(err));
      }
    },
    []
  );

  const cancelar = useCallback(async () => {
    try {
      await api.cancelarDescarga();
    } finally {
      setEstado(null); // RF-D08: cancelar deja todo como estaba
    }
  }, []);

  /** Cerrar el aviso de error (el link sigue intacto, PRD 4.4). */
  const limpiarError = useCallback(() => setEstado(null), []);

  return { motor, estado, activa, errorInicio, iniciar, cancelar, limpiarError };
}
