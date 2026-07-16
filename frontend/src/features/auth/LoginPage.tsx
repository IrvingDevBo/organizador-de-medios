import {
  Alert, Anchor, Button, Center, Group, Paper, PasswordInput, Select, Stack, Text, TextInput, Title,
} from '@mantine/core';
import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { mensajeDeError, tokenStorage } from '../../lib/apiClient';
import { activarEspacio, crearEspacio, listarEspacios } from '../../lib/espaciosApi';
import type { EspaciosInfo } from '../../lib/espaciosApi';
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
  const [aviso, setAviso] = useState('');
  const [cargando, setCargando] = useState(false);
  const [espacios, setEspacios] = useState<EspaciosInfo | null>(null);

  useEffect(() => {
    void listarEspacios().then(setEspacios).catch(() => setEspacios(null));
  }, []);

  /** Cambiar la selección = activar ese espacio en el backend. */
  async function onElegirEspacio(nombre: string | null) {
    if (!nombre || !espacios || nombre === espacios.activo) return;
    setError('');
    setAviso('');
    try {
      tokenStorage.clear(); // una sesión no cruza espacios
      setEspacios(await activarEspacio(nombre));
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function onNuevoEspacio() {
    const nombre = window.prompt('Nombre del nuevo espacio (ej. Trabajo):')?.trim();
    if (!nombre) return;
    setError('');
    try {
      tokenStorage.clear();
      setEspacios(await crearEspacio(nombre));
      setAviso(`Espacio "${nombre}" creado. Es una biblioteca nueva: regístrate para empezar.`);
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    setCargando(true);
    try {
      await login(email, password);
      navigate('/');
    } catch (err) {
      setError(mensajeDeError(err));
    } finally {
      setCargando(false);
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
            {espacios && (
              <Group align="flex-end" gap="xs">
                <Select
                  label="Espacio de trabajo"
                  data={espacios.espacios.map((e) => e.nombre)}
                  value={espacios.activo}
                  onChange={(v) => void onElegirEspacio(v)}
                  allowDeselect={false}
                  style={{ flex: 1 }}
                />
                <Button variant="default" onClick={() => void onNuevoEspacio()} title="Crear un espacio nuevo">
                  ＋
                </Button>
              </Group>
            )}

            {aviso && <Alert color="blue" variant="light">{aviso}</Alert>}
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
            <Button type="submit" loading={cargando} fullWidth>
              Entrar{espacios ? ` a ${espacios.activo}` : ''}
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
