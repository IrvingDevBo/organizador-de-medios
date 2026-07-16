import { Alert, Anchor, Badge, Button, Center, Paper, PasswordInput, Stack, Text, TextInput, Title } from '@mantine/core';
import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { mensajeDeError } from '../../lib/apiClient';
import { listarEspacios } from '../../lib/espaciosApi';
import { useAuth } from './AuthContext';

export function RegisterPage() {
  const { register } = useAuth();
  const navigate = useNavigate();
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirmar, setConfirmar] = useState('');
  const [error, setError] = useState('');
  const [cargando, setCargando] = useState(false);
  // v1.5: mostrar EN QUÉ espacio se registra el usuario (cada espacio tiene el suyo)
  const [espacio, setEspacio] = useState('');
  useEffect(() => {
    void listarEspacios().then((e) => setEspacio(e.activo)).catch(() => setEspacio(''));
  }, []);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    if (password !== confirmar) {
      setError('Las contraseñas no coinciden.');
      return;
    }
    setCargando(true);
    try {
      await register(email, password);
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
              <Text c="dimmed">Crear cuenta</Text>
              {espacio && <Badge variant="light">Espacio: {espacio}</Badge>}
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
              value={confirmar}
              onChange={(e) => setConfirmar(e.currentTarget.value)}
              required
            />
            <Button type="submit" loading={cargando} fullWidth>Registrarme</Button>
            <Text ta="center" fz="sm" c="dimmed">
              ¿Ya tienes cuenta? <Anchor component={Link} to="/login">Inicia sesión</Anchor>
            </Text>
          </Stack>
        </form>
      </Paper>
    </Center>
  );
}
