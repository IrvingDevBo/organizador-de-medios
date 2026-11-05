import axios from 'axios';

/**
 * CONCEPTO: servicio de API centralizado + INTERCEPTORES de axios.
 *
 * QUÉ: una única instancia de axios con la baseURL de la API. Todos los
 * servicios de features la importan; nadie construye URLs completas ni
 * repite headers.
 *
 * Interceptor de REQUEST: antes de salir cada petición, adjunta el token
 * JWT guardado (header "Authorization: Bearer ..."). Así NINGÚN componente
 * tiene que acordarse de la autenticación: es transversal y automática.
 *
 * Interceptor de RESPONSE: si el backend responde 401 (token vencido o
 * inválido), se limpia la sesión y se manda al login. Manejo de expiración
 * en UN solo lugar en vez de en cada llamada.
 */

export const API_URL = 'http://localhost:5058/api';

const TOKEN_KEY = 'organizador_token';
const EMAIL_KEY = 'organizador_email';

export const tokenStorage = {
  get: () => localStorage.getItem(TOKEN_KEY),
  getEmail: () => localStorage.getItem(EMAIL_KEY),
  set: (token: string, email: string) => {
    localStorage.setItem(TOKEN_KEY, token);
    localStorage.setItem(EMAIL_KEY, email);
  },
  clear: () => {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(EMAIL_KEY);
  },
};

export const apiClient = axios.create({ baseURL: API_URL });

// --- Interceptor de request: adjunta el JWT automáticamente ---
apiClient.interceptors.request.use((config) => {
  const token = tokenStorage.get();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

// --- Interceptor de response: sesión vencida → volver al login ---
apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401 && !window.location.pathname.startsWith('/login')) {
      tokenStorage.clear();
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);

/**
 * Las etiquetas <video>/<img> no pueden mandar headers HTTP, así que para
 * el streaming de medios el token viaja por query string (el backend lo
 * acepta solo en /api/media, ver Program.cs).
 */
export function mediaUrl(itemId: number): string {
  return `${API_URL}/media/${itemId}?access_token=${tokenStorage.get() ?? ''}`;
}

/**
 * v1.11 — ¿La petición se abortó a propósito (AbortController) o falló?
 * Distinguirlo importa: cancelar la preview de un link al pasar al siguiente
 * item es lo esperado, no un error que deba verse en pantalla.
 * Vive aquí para que axios siga siendo un detalle de este módulo y no se
 * importe en cada hook.
 */
export function isCanceled(err: unknown): boolean {
  return axios.isCancel(err);
}

/** Extrae el mensaje de error que envía nuestro middleware ({ error: "..." }). */
export function errorMessage(err: unknown): string {
  if (axios.isAxiosError(err)) {
    const data = err.response?.data as { error?: string; errors?: Record<string, string[]> } | undefined;
    if (data?.error) return data.error;
    if (data?.errors) return Object.values(data.errors).flat().join(' ');
    if (err.code === 'ERR_NETWORK') return 'No se pudo conectar con el servidor. ¿Está corriendo el backend?';
  }
  return 'Ocurrió un error inesperado.';
}
