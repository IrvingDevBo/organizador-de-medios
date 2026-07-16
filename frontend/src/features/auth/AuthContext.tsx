import { createContext, useCallback, useContext, useMemo, useState } from 'react';
import type { ReactNode } from 'react';
import { tokenStorage } from '../../lib/apiClient';
import * as authService from './authService';

/**
 * CONCEPTO: Context API de React para la SESIÓN + custom hook useAuth.
 *
 * QUÉ: un Context hace que el estado de sesión (¿quién está logueado?)
 * esté disponible en TODO el árbol de componentes sin pasar props nivel
 * por nivel ("prop drilling").
 *
 * POR QUÉ Context y no Zustand/Redux: el estado global real de esta app es
 * mínimo (token + email). Context es parte de React (cero dependencias) y
 * este valor cambia poquísimas veces (login/logout), así que el re-render
 * global no es un problema. Regla práctica: la herramienta más simple que
 * cubra el requisito.
 *
 * El estado inicial se LEE de localStorage: así la sesión sobrevive a un
 * refresh de la página (el token JWT es autocontenido, no hay que pedir
 * nada al servidor para "restaurarla").
 */

interface AuthState {
  email: string | null;
  isAuthenticated: boolean;
  login: (email: string, password: string) => Promise<void>;
  register: (email: string, password: string) => Promise<void>;
  logout: () => void;
}

const AuthContext = createContext<AuthState | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const [email, setEmail] = useState<string | null>(() =>
    tokenStorage.get() ? tokenStorage.getEmail() : null
  );

  // useCallback: identidad estable de las funciones entre renders, para que
  // los consumidores del contexto no re-rendericen sin necesidad.
  const login = useCallback(async (mail: string, password: string) => {
    const res = await authService.login(mail, password);
    tokenStorage.set(res.token, res.email);
    setEmail(res.email);
  }, []);

  const register = useCallback(async (mail: string, password: string) => {
    const res = await authService.register(mail, password);
    tokenStorage.set(res.token, res.email);
    setEmail(res.email);
  }, []);

  const logout = useCallback(() => {
    tokenStorage.clear();
    setEmail(null);
  }, []);

  // useMemo: el objeto de contexto solo se recrea si cambia la sesión
  const value = useMemo<AuthState>(
    () => ({ email, isAuthenticated: email !== null, login, register, logout }),
    [email, login, register, logout]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

/**
 * CONCEPTO: custom hook. Encapsula el useContext y valida que se use dentro
 * del Provider. Los componentes escriben "const { login } = useAuth()" sin
 * conocer la mecánica del contexto.
 */
export function useAuth(): AuthState {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth debe usarse dentro de <AuthProvider>');
  return ctx;
}
