import { Alert, Anchor, Badge, Button, Center, Paper, PasswordInput, Stack, Text, TextInput, Title } from '@mantine/core';
import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { errorMessage } from '../../lib/apiClient';
import { listWorkspaces } from '../../lib/workspacesApi';
import { useAuth } from './AuthContext';

export function RegisterPage() {
  const { register } = useAuth();
  const navigate = useNavigate();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  // v1.5: mostrar EN QUÉ espacio se registra el usuario (cada espacio tiene el suyo)
  const [workspace, setWorkspace] = useState('');
  useEffect(() => {
    void listWorkspaces().then((e) => setWorkspace(e.active)).catch(() => setWorkspace(''));
  }, []);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    if (password !== confirm) {
      setError('Las contraseñas no coinciden.');
      return;
    }
    setLoading(true);
    try {
      await register(email, password);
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
              <Text c="dimmed">Crear cuenta</Text>
              {workspace && <Badge variant="light">Espacio: {workspace}</Badge>}
            </Stack>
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
              description="Mínimo 8 caracteres"
              value={password}
              onChange={(e) => setPassword(e.currentTarget.value)}
              required
            />
            <PasswordInput
              label="Confirmar contraseña"
              value={confirm}
              onChange={(e) => setConfirm(e.currentTarget.value)}
              required
            />
            <Button type="submit" loading={loading} fullWidth>Registrarme</Button>
            <Text ta="center" fz="sm" c="dimmed">
              ¿Ya tienes cuenta? <Anchor component={Link} to="/login">Inicia sesión</Anchor>
            </Text>
          </Stack>
        </form>
      </Paper>
    </Center>
  );
}
