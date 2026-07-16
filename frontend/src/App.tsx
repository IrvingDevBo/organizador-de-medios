import { Route, Routes } from 'react-router-dom';
import { Layout } from './components/Layout';
import { LoginPage } from './features/auth/LoginPage';
import { ProtectedRoute } from './features/auth/ProtectedRoute';
import { RegisterPage } from './features/auth/RegisterPage';
import { BibliotecaPage } from './features/biblioteca/BibliotecaPage';
import { CategoriasPage } from './features/categorias/CategoriasPage';
import { ConfiguracionPage } from './features/configuracion/ConfiguracionPage';
import { InboxPage } from './features/inbox/InboxPage';
import { LinksPage } from './features/links/LinksPage';

/**
 * CONCEPTO: enrutamiento declarativo con react-router-dom.
 * Las rutas públicas (/login, /register) quedan fuera del guardián;
 * TODO lo demás está anidado bajo <ProtectedRoute> (exige sesión) y
 * <Layout> (barra de navegación común). Composición de rutas = composición
 * de comportamiento.
 */
export default function App() {
  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route path="/register" element={<RegisterPage />} />

      <Route element={<ProtectedRoute />}>
        <Route element={<Layout />}>
          <Route path="/" element={<InboxPage />} />
          <Route path="/links" element={<LinksPage />} />
          <Route path="/biblioteca" element={<BibliotecaPage />} />
          <Route path="/categorias" element={<CategoriasPage />} />
          <Route path="/configuracion" element={<ConfiguracionPage />} />
        </Route>
      </Route>
    </Routes>
  );
}
