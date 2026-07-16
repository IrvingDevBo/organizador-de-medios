import { Navigate, Outlet } from 'react-router-dom';
import { useAuth } from './AuthContext';

/**
 * CONCEPTO: RUTA PROTEGIDA con react-router-dom.
 * QUÉ: componente "guardián": si no hay sesión, redirige a /login;
 * si la hay, renderiza <Outlet /> (las rutas hijas anidadas).
 * POR QUÉ: la protección de navegación queda declarada UNA vez en el
 * router, en lugar de verificar la sesión dentro de cada página.
 * (La seguridad real está en el backend con [Authorize]; esto es UX.)
 */
export function ProtectedRoute() {
  const { estaAutenticado } = useAuth();
  return estaAutenticado ? <Outlet /> : <Navigate to="/login" replace />;
}
