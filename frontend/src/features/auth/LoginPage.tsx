import {
  Alert, Anchor, Button, Center, Group, Paper, PasswordInput, Select, Stack, Text, TextInput, Title,
} from '@mantine/core';
import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { errorMessage, tokenStorage } from '../../lib/apiClient';
import { activateWorkspace, createWorkspace, listWorkspaces } from '../../lib/workspacesApi';
import type { WorkspacesInfo } from '../../lib/workspacesApi';
import { useAuth } from './AuthContext';

/**
 * Formulario controlado con componentes de Mantine.
 *
 * v1.5 (PRD espacios de trabajo, flujo decidido por el usuario):
 * PRIMERO se elige el espacio (o se crea uno nuevo), DESPUÉS se ingresan
 * las credenciales DE ESE espacio, y recién entonces se entra. Elegir un
 * espacio activa su BD en el backend al instante (RF-E03/E04).
 */
export function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [notice, setNotice] = useState('');
  const [loading, setLoading] = useState(false);
  const [workspaces, setWorkspaces] = useState<WorkspacesInfo | null>(null);

  useEffect(() => {
    void listWorkspaces().then(setWorkspaces).catch(() => setWorkspaces(null));
  }, []);

  /** Cambiar la selección = activar ese espacio en el backend. */
  async function onSelectWorkspace(name: string | null) {
    if (!name || !workspaces || name === workspaces.active) return;
    setError('');
    setNotice('');
    try {
      tokenStorage.clear(); // una sesión no cruza espacios
      setWorkspaces(await activateWorkspace(name));
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function onNewWorkspace() {
    const name = window.prompt('Nombre del nuevo espacio (ej. Trabajo):')?.trim();
    if (!name) return;
    setError('');
    try {
      tokenStorage.clear();
      setWorkspaces(await createWorkspace(name));
      setNotice(`Espacio "${name}" creado. Es una biblioteca nueva: regístrate para empezar.`);
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      await login(email, password);
      navigate('/');
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setLoading(false);
    }
  }

  return (
    <Center mih="100vh" p="md">
      <Paper withBorder shadow="md" p="xl" radius="md" w="100%" maw={400}>
        <form onSubmit={onSubmit}>
          <Stack>
            <Stack gap={4} align="center">
              <Title order={3}>📁 Organizador de Medios</Title>
              <Text c="dimmed">Iniciar sesión</Text>
            </Stack>

            {/* v1.5: elegir el espacio ANTES de las credenciales */}
            {workspaces && (
              <Group align="flex-end" gap="xs">
                <Select
                  label="Espacio de trabajo"
                  data={workspaces.workspaces.map((w) => w.name)}
                  value={workspaces.active}
                  onChange={(v) => void onSelectWorkspace(v)}
                  allowDeselect={false}
                  style={{ flex: 1 }}
                />
                <Button variant="default" onClick={() => void onNewWorkspace()} title="Crear un espacio nuevo">
                  ＋
                </Button>
              </Group>
            )}

            {notice && <Alert color="blue" variant="light">{notice}</Alert>}
            {error && <Alert color="red" variant="light">{error}</Alert>}

            <TextInput
              label="Email"
              type="email"
              value={email}
              onChange={(e) => setEmail(e.currentTarget.value)}
              required
              autoFocus
            />
            <PasswordInput
              label="Contraseña"
              value={password}
              onChange={(e) => setPassword(e.currentTarget.value)}
              required
            />
            <Button type="submit" loading={loading} fullWidth>
              Entrar{workspaces ? ` a ${workspaces.active}` : ''}
            </Button>
            <Text ta="center" fz="sm" c="dimmed">
              ¿No tienes cuenta en este espacio? <Anchor component={Link} to="/register">Regístrate</Anchor>
            </Text>
          </Stack>
        </form>
      </Paper>
    </Center>
  );
}
