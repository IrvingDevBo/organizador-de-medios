import { apiClient } from '../../lib/apiClient';
import type { Categoria } from '../../types';

export async function listar(): Promise<Categoria[]> {
  const { data } = await apiClient.get<Categoria[]>('/categorias');
  return data;
}

// v1.8: crear/editar aceptan el emoji de la categoría (opcional)
export async function crear(nombre: string, icono: string | null = null): Promise<Categoria> {
  const { data } = await apiClient.post<Categoria>('/categorias', { nombre, icono });
  return data;
}

export async function renombrar(id: number, nombre: string, icono: string | null = null): Promise<Categoria> {
  const { data } = await apiClient.put<Categoria>(`/categorias/${id}`, { nombre, icono });
  return data;
}

export async function eliminar(id: number): Promise<void> {
  await apiClient.delete(`/categorias/${id}`);
}
