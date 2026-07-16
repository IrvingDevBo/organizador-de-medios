import { Alert, Badge, Button, Card, Group, Stack, Text, TextInput, Title } from '@mantine/core';
import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { mensajeDeError } from '../../lib/apiClient';
import * as service from './configuracionService';
import type { PapeleraInfo } from './configuracionService';

/**
 * RF-01: configurar la carpeta inbox y la raíz organizada desde la UI.
 * Si las carpetas no existen, el backend las crea al guardar.
 *
 * v1.4 (PRD papelera propia): + carpeta "Para eliminar" (opcional, con
 * default derivado) y la tarjeta de gestión de la papelera: cuántos
 * archivos esperan borrado, abrirla en el Explorador (RF-DEL04) y
 * vaciarla hacia la Papelera de Windows (RF-DEL06).
 */
export function ConfiguracionPage() {
  const [rutaInbox, setRutaInbox] = useState('');
  const [rutaOrganizado, setRutaOrganizado] = useState('');
  const [rutaParaEliminar, setRutaParaEliminar] = useState('');
  const [rutaEfectiva, setRutaEfectiva] = useState('');
  const [mensaje, setMensaje] = useState('');
  const [error, setError] = useState('');
  const [papelera, setPapelera] = useState<PapeleraInfo | null>(null);

  async function cargarPapelera() {
    try {
      setPapelera(await service.papeleraInfo());
    } catch {
      setPapelera(null); // sin configuración aún: la tarjeta no se muestra
    }
  }

  useEffect(() => {
    void service.obtener().then((c) => {
      setRutaInbox(c.rutaInbox);
      setRutaOrganizado(c.rutaOrganizado);
      setRutaEfectiva(c.rutaParaEliminar);
      if (c.configurado) void cargarPapelera();
    });
  }, []);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    setMensaje('');
    try {
      await guardarConfiguracion(false);
    } catch (err) {
      const msg = mensajeDeError(err);
      // v1.5 (RF-E09): la carpeta pertenece a otro espacio → la app advierte
      // nombrando al dueño y sugiere otra carpeta; el usuario puede
      // continuar de todos modos con confirmación explícita.
      if (msg.includes('ya la está usando el espacio')) {
        if (window.confirm(`${msg}\n\n¿Continuar de todos modos?`)) {
          try {
            await guardarConfiguracion(true);
            return;
          } catch (err2) {
            setError(mensajeDeError(err2));
            return;
          }
        }
      }
      setError(msg);
    }
  }

  async function guardarConfiguracion(confirmar: boolean) {
    const c = await service.guardar(
      rutaInbox.trim(),
      rutaOrganizado.trim(),
      rutaParaEliminar.trim() || null, // vacío = usar el default
      confirmar
    );
    setRutaInbox(c.rutaInbox);
    setRutaOrganizado(c.rutaOrganizado);
    setRutaEfectiva(c.rutaParaEliminar);
    setMensaje('Configuración guardada. Las carpetas se crearon si no existían.');
    await cargarPapelera();
  }

  async function abrirPapelera() {
    setError('');
    try {
      await service.papeleraAbrir();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function vaciarPapelera() {
    if (!papelera) return;
    if (!window.confirm(
      `¿Enviar los ${papelera.cantidadArchivos} archivo(s) de "Para eliminar" a la Papelera de Windows?\n` +
      'Desde ahí siguen siendo recuperables.'
    )) return;
    setError('');
    try {
      const r = await service.papeleraVaciar();
      setMensaje(`Se enviaron ${r.enviados} archivo(s) a la Papelera de Windows.`);
      await cargarPapelera();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  return (
    <Stack maw={560}>
      <div>
        <Title order={2}>Configuración</Title>
        <Text c="dimmed">
          Define dónde cae el contenido nuevo (inbox) y dónde se guarda lo clasificado (una subcarpeta
          por categoría).
        </Text>
      </div>

      {mensaje && <Alert color="green" variant="light">{mensaje}</Alert>}
      {error && <Alert color="red" variant="light">{error}</Alert>}

      <form onSubmit={onSubmit}>
        <Stack>
          <TextInput
            label="Carpeta inbox"
            description="Se escanea con TODAS sus subcarpetas (v1.4)"
            placeholder="D:\Medios\Inbox"
            value={rutaInbox}
            onChange={(e) => setRutaInbox(e.currentTarget.value)}
            required
          />
          <TextInput
            label="Carpeta organizada (raíz de categorías)"
            placeholder="D:\Medios\Organizado"
            value={rutaOrganizado}
            onChange={(e) => setRutaOrganizado(e.currentTarget.value)}
            required
          />
          <TextInput
            label="Carpeta 'Para eliminar' (opcional)"
            description={`Vacío = usar el default${rutaEfectiva ? `: ${rutaEfectiva}` : ' (dentro de la organizada)'}`}
            placeholder="Dejar vacío para el default"
            value={rutaParaEliminar}
            onChange={(e) => setRutaParaEliminar(e.currentTarget.value)}
          />
          <Button type="submit" style={{ alignSelf: 'flex-start' }}>Guardar</Button>
        </Stack>
      </form>

      {/* v1.4: gestión de la carpeta "Para eliminar" */}
      {papelera && (
        <Card withBorder padding="lg">
          <Stack gap="sm">
            <Group>
              <Title order={4}>🗑 Para eliminar</Title>
              <Badge variant="light" color={papelera.cantidadArchivos > 0 ? 'orange' : 'gray'}>
                {papelera.cantidadArchivos} archivo(s)
              </Badge>
            </Group>
            <Text c="dimmed" fz="sm">
              Los elementos que eliminas se mueven aquí (no a la Papelera de Windows). Tú decides
              cuándo borrarlos de verdad: hazlo a mano desde el Explorador, o usa "Vaciar" para
              mandarlos a la Papelera de Windows.
            </Text>
            <Text fz="xs" c="dimmed" style={{ wordBreak: 'break-all' }}>📁 {papelera.ruta}</Text>
            <Group>
              <Button variant="default" onClick={() => void abrirPapelera()}>
                📂 Abrir en el Explorador
              </Button>
              <Button
                variant="light"
                color="red"
                disabled={papelera.cantidadArchivos === 0}
                onClick={() => void vaciarPapelera()}
              >
                Vaciar → Papelera de Windows
              </Button>
            </Group>
          </Stack>
        </Card>
      )}
    </Stack>
  );
}
