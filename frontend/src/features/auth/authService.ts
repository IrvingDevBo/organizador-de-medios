import { apiClient } from '../../lib/apiClient';

/**
 * Servicio de la feature "auth" (arquitectura feature-folder): las llamadas
 * HTTP de autenticación viven aquí, separadas de los componentes. Los
 * componentes hablan con funciones tipadas, no con axios directamente.
 */

export interface AuthResponse {
  token: string;
  email: string;
  expiresAt: string;
}

export async function login(email: string, password: string): Promise<AuthResponse> {
  const { data } = await apiClient.post<AuthResponse>('/auth/login', { email, password });
  return data;
}

export async function register(email: string, password: string): Promise<AuthResponse> {
  const { data } = await apiClient.post<AuthResponse>('/auth/register', { email, password });
  return data;
}
