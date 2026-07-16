import { AppShell, Badge, Button, Group, Menu, Text } from '@mantine/core';
import { useEffect, useState } from 'react';
import { NavLink as RouterNavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { mensajeDeError, tokenStorage } from '../lib/apiClient';
import {
  activarEspacio, crearEspacio, listarEspacios, quitarEspacio, renombrarEspacio,
} from '../lib/espaciosApi';
import type { EspaciosInfo } from '../lib/espaciosApi';
import { useAuth } from '../features/auth/AuthContext';

/**
 * Layout con AppShell de Mantine: cabecera fija + área de contenido, con
 * rutas anidadas de react-router-dom (<Outlet/> es el hueco de la página
 * activa).
 *
 * v1.5 (PRD espacios de trabajo): la cabecera muestra SIEMPRE el espacio
 * activo (RF-E06) y su menú permite cambiar/crear/renombrar/quitar.
 * Cambiar de espacio cierra la sesión local y lleva al login del destino
 * (RF-E07: cada espacio tiene su propio usuario; el token viejo además es
 * rechazado por el backend gracias al claim de espacio).
 */
const enlaces = [
  { to: '/', label: 'Inbox' },
  { to: '/links', label: 'Links' },
  { to: '/biblioteca', label: 'Biblioteca' },
  { to: '/categorias', label: 'Categorías' },
  { to: '/configuracion', label: 'Configuración' },
];

export function Layout() {
  const { email, logout } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [espacios, setEspacios] = useState<EspaciosInfo | null>(null);

  useEffect(() => {
    void listarEspacios().then(setEspacios).catch(() => setEspacios(null));
  }, []);

  // RF-E10 (Could): el título de la pestaña incluye el espacio
  useEffect(() => {
    document.title = espacios ? `Organizador — ${espacios.activo}` : 'Organizador de Medios';
  }, [espacios]);

  /** Cambiar de espacio: activar en el backend → cerrar sesión local → login del destino. */
  async function cambiarEspacio(nombre: string) {
    if (!espacios || nombre === espacios.activo) return;
    if (!window.confirm(`¿Cambiar al espacio "${nombre}"?\nSe cerrará tu sesión actual y entrarás con las credenciales de ese espacio.`)) return;
    try {
      await activarEspacio(nombre); // aquí puede rechazar si hay descarga/lote en curso (RF-E08)
      tokenStorage.clear();
      window.location.href = '/login';
    } catch (err) {
      window.alert(mensajeDeError(err));
    }
  }

  async function nuevoEspacio() {
    const nombre = window.prompt('Nombre del nuevo espacio (ej. Trabajo):')?.trim();
    if (!nombre) return;
    try {
      await crearEspacio(nombre);
      tokenStorage.clear();
      window.location.href = '/register'; // espacio nuevo = usuario nuevo
    } catch (err) {
      window.alert(mensajeDeError(err));
    }
  }

  async function renombrarActual() {
    if (!espacios) return;
    const nuevo = window.prompt(`Nuevo nombre para el espacio "${espacios.activo}":`, espacios.activo)?.trim();
    if (!nuevo || nuevo === espacios.activo) return;
    try {
      await renombrarEspacio(espacios.activo, nuevo);
      // El token quedó atado al nombre viejo (claim) → re-login limpio
      tokenStorage.clear();
      window.location.href = '/login';
    } catch (err) {
      window.alert(mensajeDeError(err));
    }
  }

  async function quitarUno(nombre: string) {
    if (!window.confirm(
      `¿Quitar "${nombre}" de la lista de espacios?\nSu base de datos y sus carpetas NO se borran; puedes volver a agregarlo después.`)) return;
    try {
      setEspacios(await quitarEspacio(nombre));
    } catch (err) {
      window.alert(mensajeDeError(err));
    }
  }

  return (
    <AppShell header={{ height: 60 }} padding="md">
      <AppShell.Header>
        <Group h="100%" px="md" gap="lg" wrap="nowrap">
          <Group gap="xs" wrap="nowrap">
            <Text fw={700} style={{ whiteSpace: 'nowrap' }}>📁 Organizador</Text>
            {/* v1.5: espacio activo, siempre visible, con menú de espacios */}
            {espacios && (
              <Menu shadow="md" width={260}>
                <Menu.Target>
                  <Badge
                    variant={espacios.activo === 'Personal' ? 'light' : 'filled'}
                    color={espacios.activo === 'Personal' ? 'gray' : 'teal'}
                    style={{ cursor: 'pointer', textTransform: 'none' }}
                    title="Espacio de trabajo activo — clic para cambiar"
                  >
                    {espacios.activo} ▾
                  </Badge>
                </Menu.Target>
                <Menu.Dropdown>
                  <Menu.Label>Espacios de trabajo</Menu.Label>
                  {espacios.espacios.map((e) => (
                    <Menu.Item
                      key={e.nombre}
                      disabled={e.esActivo}
                      onClick={() => void cambiarEspacio(e.nombre)}
                      rightSection={
                        !e.esActivo && espacios.espacios.length > 1 ? (
                          <Text
                            span
                            c="dimmed"
                            fz="xs"
                            title="Quitar de la lista (no borra nada)"
                            onClick={(ev) => {
                              ev.stopPropagation();
                              void quitarUno(e.nombre);
                            }}
                          >
                            ✕
                          </Text>
                        ) : null
                      }
                    >
                      {e.esActivo ? `✓ ${e.nombre}` : e.nombre}
                    </Menu.Item>
                  ))}
                  <Menu.Divider />
                  <Menu.Item onClick={() => void nuevoEspacio()}>＋ Nuevo espacio…</Menu.Item>
                  <Menu.Item onClick={() => void renombrarActual()}>✏ Renombrar actual…</Menu.Item>
                </Menu.Dropdown>
              </Menu>
            )}
          </Group>
          <Group gap={4} style={{ flex: 1 }}>
            {enlaces.map((e) => {
              const activo = e.to === '/' ? location.pathname === '/' : location.pathname.startsWith(e.to);
              return (
                <Button
                  key={e.to}
                  component={RouterNavLink}
                  to={e.to}
                  variant={activo ? 'filled' : 'subtle'}
                  color={activo ? 'blue' : 'gray'}
                  size="sm"
                >
                  {e.label}
                </Button>
              );
            })}
          </Group>
          <Group gap="sm" wrap="nowrap">
            <Text c="dimmed" fz="sm" visibleFrom="sm">{email}</Text>
            <Button variant="default" size="sm" onClick={() => { logout(); navigate('/login'); }}>
              Salir
            </Button>
          </Group>
        </Group>
      </AppShell.Header>

      <AppShell.Main>
        <div style={{ maxWidth: 1100, margin: '0 auto' }}>
          <Outlet />
        </div>
      </AppShell.Main>
    </AppShell>
  );
}
