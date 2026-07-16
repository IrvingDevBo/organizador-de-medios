import { apiClient } from '../../lib/apiClient';
import type { Category } from '../../types';

export async function list(): Promise<Category[]> {
  const { data } = await apiClient.get<Category[]>('/categories');
  return data;
}

// v1.8: crear/editar aceptan el emoji de la categoría (opcional)
export async function create(name: string, icon: string | null = null): Promise<Category> {
  const { data } = await apiClient.post<Category>('/categories', { name, icon });
  return data;
}

export async function rename(id: number, name: string, icon: string | null = null): Promise<Category> {
  const { data } = await apiClient.put<Category>(`/categories/${id}`, { name, icon });
  return data;
}

export async function remove(id: number): Promise<void> {
  await apiClient.delete(`/categories/${id}`);
}
