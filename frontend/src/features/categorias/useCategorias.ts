import { useCallback, useEffect, useState } from 'react';
import type { Categoria } from '../../types';
import * as service from './categoriasService';

/**
 * CONCEPTO: CUSTOM HOOK.
 * QUÉ: función que encapsula lógica con hooks (estado + efectos) para
 * reutilizarla en varios componentes. Este carga las categorías y expone
 * "recargar" para refrescarlas tras crear/renombrar/eliminar.
 * POR QUÉ: el inbox, la biblioteca, los links y la página de categorías
 * necesitan la lista; sin el hook, los cuatro repetirían el mismo
 * useEffect + useState (DRY).
 */
export function useCategorias() {
  const [categorias, setCategorias] = useState<Categoria[]>([]);
  const [cargando, setCargando] = useState(true);

  const recargar = useCallback(async () => {
    setCargando(true);
    try {
      setCategorias(await service.listar());
    } finally {
      setCargando(false);
    }
  }, []);

  // useEffect con [recargar]: se ejecuta al montar el componente
  // (recargar tiene identidad estable gracias a useCallback).
  useEffect(() => {
    void recargar();
  }, [recargar]);

  return { categorias, cargando, recargar };
}
