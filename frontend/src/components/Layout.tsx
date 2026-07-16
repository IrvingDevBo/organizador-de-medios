import { AppShell, Badge, Button, Group, Menu, Text } from '@mantine/core';
import { useEffect, useState } from 'react';
import { NavLink as RouterNavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { errorMessage, tokenStorage } from '../lib/apiClient';
import {
  activateWorkspace, createWorkspace, listWorkspaces, removeWorkspace, renameWorkspace,
} from '../lib/workspacesApi';
import type { WorkspacesInfo } from '../lib/workspacesApi';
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
const links = [
  { to: '/', label: 'Inbox' },
  { to: '/links', label: 'Links' },
  { to: '/library', label: 'Biblioteca' },
  { to: '/categories', label: 'Categorías' },
  { to: '/settings', label: 'Configuración' },
];

export function Layout() {
  const { email, logout } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [workspaces, setWorkspaces] = useState<WorkspacesInfo | null>(null);

  useEffect(() => {
    void listWorkspaces().then(setWorkspaces).catch(() => setWorkspaces(null));
  }, []);

  // RF-E10 (Could): el título de la pestaña incluye el espacio
  useEffect(() => {
    document.title = workspaces ? `Organizador — ${workspaces.active}` : 'Organizador de Medios';
  }, [workspaces]);

  /** Cambiar de espacio: activar en el backend → cerrar sesión local → login del destino. */
  async function switchWorkspace(name: string) {
    if (!workspaces || name === workspaces.active) return;
    if (!window.confirm(`¿Cambiar al espacio "${name}"?\nSe cerrará tu sesión actual y entrarás con las credenciales de ese espacio.`)) return;
    try {
      await activateWorkspace(name); // aquí puede rechazar si hay descarga/lote en curso (RF-E08)
      tokenStorage.clear();
      window.location.href = '/login';
    } catch (err) {
      window.alert(errorMessage(err));
    }
  }

  async function newWorkspace() {
    const name = window.prompt('Nombre del nuevo espacio (ej. Trabajo):')?.trim();
    if (!name) return;
    try {
      await createWorkspace(name);
      tokenStorage.clear();
      window.location.href = '/register'; // espacio nuevo = usuario nuevo
    } catch (err) {
      window.alert(errorMessage(err));
    }
  }

  async function renameCurrent() {
    if (!workspaces) return;
    const fresh = window.prompt(`Nuevo nombre para el espacio "${workspaces.active}":`, workspaces.active)?.trim();
    if (!fresh || fresh === workspaces.active) return;
    try {
      await renameWorkspace(workspaces.active, fresh);
      // El token quedó atado al nombre viejo (claim) → re-login limpio
      tokenStorage.clear();
      window.location.href = '/login';
    } catch (err) {
      window.alert(errorMessage(err));
    }
  }

  async function removeOne(name: string) {
    if (!window.confirm(
      `¿Quitar "${name}" de la lista de espacios?\nSu base de datos y sus carpetas NO se borran; puedes volver a agregarlo después.`)) return;
    try {
      setWorkspaces(await removeWorkspace(name));
    } catch (err) {
      window.alert(errorMessage(err));
    }
  }

  return (
    <AppShell header={{ height: 60 }} padding="md">
      <AppShell.Header>
        <Group h="100%" px="md" gap="lg" wrap="nowrap">
          <Group gap="xs" wrap="nowrap">
            <Text fw={700} style={{ whiteSpace: 'nowrap' }}>📁 Organizador</Text>
            {/* v1.5: espacio activo, siempre visible, con menú de espacios */}
            {workspaces && (
              <Menu shadow="md" width={260}>
                <Menu.Target>
                  <Badge
                    variant={workspaces.active === 'Personal' ? 'light' : 'filled'}
                    color={workspaces.active === 'Personal' ? 'gray' : 'teal'}
                    style={{ cursor: 'pointer', textTransform: 'none' }}
                    title="Espacio de trabajo activo — clic para cambiar"
                  >
                    {workspaces.active} ▾
                  </Badge>
                </Menu.Target>
                <Menu.Dropdown>
                  <Menu.Label>Espacios de trabajo</Menu.Label>
                  {workspaces.workspaces.map((w) => (
                    <Menu.Item
                      key={w.name}
                      disabled={w.isActive}
                      onClick={() => void switchWorkspace(w.name)}
                      rightSection={
                        !w.isActive && workspaces.workspaces.length > 1 ? (
                          <Text
                            span
                            c="dimmed"
                            fz="xs"
                            title="Quitar de la lista (no borra nada)"
                            onClick={(ev) => {
                              ev.stopPropagation();
                              void removeOne(w.name);
                            }}
                          >
                            ✕
                          </Text>
                        ) : null
                      }
                    >
                      {w.isActive ? `✓ ${w.name}` : w.name}
                    </Menu.Item>
                  ))}
                  <Menu.Divider />
                  <Menu.Item onClick={() => void newWorkspace()}>＋ Nuevo espacio…</Menu.Item>
                  <Menu.Item onClick={() => void renameCurrent()}>✏ Renombrar actual…</Menu.Item>
                </Menu.Dropdown>
              </Menu>
            )}
          </Group>
          <Group gap={4} style={{ flex: 1 }}>
            {links.map((l) => {
              const active = l.to === '/' ? location.pathname === '/' : location.pathname.startsWith(l.to);
              return (
                <Button
                  key={l.to}
                  component={RouterNavLink}
                  to={l.to}
                  variant={active ? 'filled' : 'subtle'}
                  color={active ? 'blue' : 'gray'}
                  size="sm"
                >
                  {l.label}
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
