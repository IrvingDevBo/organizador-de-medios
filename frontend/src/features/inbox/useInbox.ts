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
  const [indice, setIndice] = useState(0);
  const [cargando, setCargando] = useState(true);

  const recargar = useCallback(async () => {
    setCargando(true);
    try {
      const data = await service.escanear();
      setItems(data);
      setIndice(0);
    } finally {
      setCargando(false);
    }
  }, []);

  useEffect(() => {
    void recargar();
  }, [recargar]);

  // useMemo: valor derivado del estado; se recalcula solo cuando cambia
  const actual = useMemo(
    () => (items.length > 0 && indice < items.length ? items[indice] : null),
    [items, indice]
  );

  /** Quita el item actual de la cola (ya clasificado/eliminado/pendiente) y avanza (PRD 7.1 paso 5). */
  const quitarActual = useCallback(() => {
    setItems((prev) => {
      const nuevos = prev.filter((_, i) => i !== indice);
      // el índice se mantiene: al quitar, el siguiente elemento "cae" en él
      setIndice((idx) => Math.min(idx, Math.max(0, nuevos.length - 1)));
      return nuevos;
    });
  }, [indice]);

  /** Saltar (RF-14): el item permanece en el inbox, solo avanzamos. */
  const saltar = useCallback(() => {
    setIndice((idx) => (idx + 1 < items.length ? idx + 1 : 0));
  }, [items.length]);

  const irA = useCallback((i: number) => setIndice(i), []);

  return { items, actual, indice, cargando, recargar, quitarActual, saltar, irA };
}
