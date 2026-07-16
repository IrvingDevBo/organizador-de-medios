import { useCallback, useEffect, useMemo, useState } from 'react';
import type { MediaItem } from '../../types';
import * as service from './inboxService';

/**
 * CONCEPTO: custom hook con la lógica COMPLETA del flujo de revisión
 * (PRD 7.1). El componente InboxPage queda casi solo con el renderizado;
 * toda la mecánica de "cola de revisión" (elemento actual, avanzar,
 * saltar, quitar de la lista) vive aquí y es testeable por separado.
 */
export function useInbox() {
  const [items, setItems] = useState<MediaItem[]>([]);
  const [index, setIndex] = useState(0);
  const [loading, setLoading] = useState(true);

  const reload = useCallback(async () => {
    setLoading(true);
    try {
      const data = await service.scan();
      setItems(data);
      setIndex(0);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void reload();
  }, [reload]);

  // useMemo: valor derivado del estado; se recalcula solo cuando cambia
  const current = useMemo(
    () => (items.length > 0 && index < items.length ? items[index] : null),
    [items, index]
  );

  /** Quita el item actual de la cola (ya clasificado/eliminado/pendiente) y avanza (PRD 7.1 paso 5). */
  const removeCurrent = useCallback(() => {
    setItems((prev) => {
      const next = prev.filter((_, i) => i !== index);
      // el índice se mantiene: al quitar, el siguiente elemento "cae" en él
      setIndex((idx) => Math.min(idx, Math.max(0, next.length - 1)));
      return next;
    });
  }, [index]);

  /** Saltar (RF-14): el item permanece en el inbox, solo avanzamos. */
  const skip = useCallback(() => {
    setIndex((idx) => (idx + 1 < items.length ? idx + 1 : 0));
  }, [items.length]);

  const goTo = useCallback((i: number) => setIndex(i), []);

  return { items, current, index, loading, reload, removeCurrent, skip, goTo };
}
