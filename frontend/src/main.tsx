import '@mantine/core/styles.css';
import '@mantine/notifications/styles.css';

import { MantineProvider } from '@mantine/core';
import { Notifications } from '@mantine/notifications';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import App from './App';
import { AuthProvider } from './features/auth/AuthContext';
import { theme } from './theme';
import './index.css';

/**
 * Punto de entrada. El orden de los providers importa:
 * MantineProvider (tema + estilos) → Notifications (toasts) →
 * BrowserRouter (navegación) → AuthProvider (sesión) → App (rutas).
 *
 * defaultColorScheme="dark": la app arranca en modo oscuro (Mantine trae
 * el tema oscuro nativo, por eso encaja con el diseño original).
 */
createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <MantineProvider theme={theme} defaultColorScheme="dark">
      <Notifications position="top-right" />
      <BrowserRouter>
        <AuthProvider>
          <App />
        </AuthProvider>
      </BrowserRouter>
    </MantineProvider>
  </StrictMode>
);
