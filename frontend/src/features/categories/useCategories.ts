import { useCallback, useEffect, useState } from 'react';
import type { Category } from '../../types';
import * as service from './categoriesService';

/**
 * CONCEPTO: CUSTOM HOOK.
 * QUÉ: función que encapsula lógica con hooks (estado + efectos) para
 * reutilizarla en varios componentes. Este carga las categorías y expone
 * "reload" para refrescarlas tras crear/renombrar/eliminar.
 * POR QUÉ: el inbox, la biblioteca, los links y la página de categorías
 * necesitan la lista; sin el hook, los cuatro repetirían el mismo
 * useEffect + useState (DRY).
 */
export function useCategories() {
  const [categories, setCategories] = useState<Category[]>([]);
  const [loading, setLoading] = useState(true);

  const reload = useCallback(async () => {
    setLoading(true);
    try {
      setCategories(await service.list());
    } finally {
      setLoading(false);
    }
  }, []);

  // useEffect con [reload]: se ejecuta al montar el componente
  // (reload tiene identidad estable gracias a useCallback).
  useEffect(() => {
    void reload();
  }, [reload]);

  return { categories, loading, reload };
}
