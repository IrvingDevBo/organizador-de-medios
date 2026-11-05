import { useCallback, useEffect, useState } from 'react';
import { isCanceled } from '../../lib/apiClient';
import { getPreview, type LinkPreview } from './linkPreviewService';

/**
 * v1.11 — CUSTOM HOOK de la previsualización de links (PRD C1, C9, C10).
 *
 * CONCEPTO: custom hook = lógica con estado, reutilizable y fuera del
 * componente. La página no sabe de peticiones, cancelaciones ni reintentos:
 * pide `useLinkPreview(id)` y recibe qué mostrar.
 *
 * Decisión del PRD (C1): la preview se dispara SOLA al mostrarse el link, sin
 * botón. Es reversible a propósito — si los 2–5 s de espera molestan en uso
 * real, se quita el efecto automático y queda `retry` como "Previsualizar".
 *
 * CONCEPTO: limpieza del useEffect + AbortController. La función que devuelve
 * el efecto corre cuando cambia el item o se desmonta el componente, y ahí se
 * aborta la petición en vuelo (PRD: "cancelar las previews de links que ya no
 * están en pantalla"). El flag `active` evita además la CARRERA clásica: dos
 * respuestas lentas que vuelven desordenadas y la vieja pisa a la nueva —
 * verías la preview del link anterior sobre el link actual.
 */
export function useLinkPreview(itemId: number | null) {
  const [preview, setPreview] = useState<LinkPreview | null>(null);
  const [loading, setLoading] = useState(false);
  const [failed, setFailed] = useState(false);

  // Contador de reintentos: incluirlo en las deps del efecto hace que
  // "Reintentar" (C10) vuelva a lanzarlo sin duplicar la lógica de carga.
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    if (itemId === null) {
      setPreview(null);
      setLoading(false);
      setFailed(false);
      return;
    }

    let active = true;
    const controller = new AbortController();

    setLoading(true);
    setFailed(false);
    setPreview(null);

    void (async () => {
      try {
        const data = await getPreview(itemId, controller.signal);
        if (active) setPreview(data);
      } catch (err) {
        // Abortada: el usuario ya pasó a otro item. No es un fallo.
        if (isCanceled(err) || !active) return;
        setFailed(true);
      } finally {
        if (active) setLoading(false);
      }
    })();

    return () => {
      active = false;
      controller.abort();
    };
  }, [itemId, attempt]);

  const retry = useCallback(() => setAttempt((a) => a + 1), []);

  return { preview, loading, failed, retry };
}
