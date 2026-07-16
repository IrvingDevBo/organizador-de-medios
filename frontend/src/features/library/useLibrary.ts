import { useCallback, useEffect, useState } from 'react';
import type { MediaItem } from '../../types';
import * as service from './libraryService';
import type { LibraryFilters } from './libraryService';

/**
 * Custom hook de la biblioteca: mantiene los filtros y vuelve a consultar
 * la API cada vez que cambian (useEffect con [filters] como dependencia).
 * El filtrado real ocurre en SQL en el backend; el frontend solo declara
 * qué quiere ver.
 */
export function useLibrary() {
  const [filters, setFilters] = useState<LibraryFilters>({});
  const [items, setItems] = useState<MediaItem[]>([]);
  const [loading, setLoading] = useState(true);

  const reload = useCallback(async () => {
    setLoading(true);
    try {
      setItems(await service.search(filters));
    } finally {
      setLoading(false);
    }
  }, [filters]);

  useEffect(() => {
    void reload();
  }, [reload]);

  const changeFilter = useCallback((changes: Partial<LibraryFilters>) => {
    setFilters((prev) => ({ ...prev, ...changes }));
  }, []);

  return { items, filters, loading, changeFilter, reload };
}
