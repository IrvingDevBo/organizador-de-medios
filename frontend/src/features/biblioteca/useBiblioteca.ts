import { useCallback, useEffect, useState } from 'react';
import type { MediaItem } from '../../types';
import * as service from './bibliotecaService';
import type { FiltrosBiblioteca } from './bibliotecaService';

/**
 * Custom hook de la biblioteca: mantiene los filtros y vuelve a consultar
 * la API cada vez que cambian (useEffect con [filtros] como dependencia).
 * El filtrado real ocurre en SQL en el backend; el frontend solo declara
 * qué quiere ver.
 */
export function useBiblioteca() {
  const [filtros, setFiltros] = useState<FiltrosBiblioteca>({});
  const [items, setItems] = useState<MediaItem[]>([]);
  const [cargando, setCargando] = useState(true);

  const recargar = useCallback(async () => {
    setCargando(true);
    try {
      setItems(await service.buscar(filtros));
    } finally {
      setCargando(false);
    }
  }, [filtros]);

  useEffect(() => {
    void recargar();
  }, [recargar]);

  const cambiarFiltro = useCallback((cambios: Partial<FiltrosBiblioteca>) => {
    setFiltros((prev) => ({ ...prev, ...cambios }));
  }, []);

  return { items, filtros, cargando, cambiarFiltro, recargar };
}
