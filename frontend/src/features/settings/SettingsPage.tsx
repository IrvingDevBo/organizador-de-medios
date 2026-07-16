import { Alert, Badge, Button, Card, Group, Stack, Text, TextInput, Title } from '@mantine/core';
import { useEffect, useState } from 'react';
import type { FormEvent } from 'react';
import { errorMessage } from '../../lib/apiClient';
import * as service from './settingsService';
import type { TrashInfo } from './settingsService';

/**
 * RF-01: configurar la carpeta inbox y la raíz organizada desde la UI.
 * Si las carpetas no existen, el backend las crea al guardar.
 *
 * v1.4 (PRD papelera propia): + carpeta "Para eliminar" (opcional, con
 * default derivado) y la tarjeta de gestión de la papelera: cuántos
 * archivos esperan borrado, abrirla en el Explorador (RF-DEL04) y
 * vaciarla hacia la Papelera de Windows (RF-DEL06).
 */
export function SettingsPage() {
  const [inboxPath, setInboxPath] = useState('');
  const [organizedPath, setOrganizedPath] = useState('');
  const [toDeletePath, setToDeletePath] = useState('');
  const [effectivePath, setEffectivePath] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [trash, setTrash] = useState<TrashInfo | null>(null);

  async function loadTrash() {
    try {
      setTrash(await service.trashInfo());
    } catch {
      setTrash(null); // sin configuración aún: la tarjeta no se muestra
    }
  }

  useEffect(() => {
    void service.get().then((c) => {
      setInboxPath(c.inboxPath);
      setOrganizedPath(c.organizedPath);
      setEffectivePath(c.toDeletePath);
      if (c.configured) void loadTrash();
    });
  }, []);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    setMessage('');
    try {
      await saveSettings(false);
    } catch (err) {
      const msg = errorMessage(err);
      // v1.5 (RF-E09): la carpeta pertenece a otro espacio → la app advierte
      // nombrando al dueño y sugiere otra carpeta; el usuario puede
      // continuar de todos modos con confirmación explícita.
      if (msg.includes('ya la está usando el espacio')) {
        if (window.confirm(`${msg}\n\n¿Continuar de todos modos?`)) {
          try {
            await saveSettings(true);
            return;
          } catch (err2) {
            setError(errorMessage(err2));
            return;
          }
        }
      }
      setError(msg);
    }
  }

  async function saveSettings(confirm: boolean) {
    const c = await service.save(
      inboxPath.trim(),
      organizedPath.trim(),
      toDeletePath.trim() || null, // vacío = usar el default
      confirm
    );
    setInboxPath(c.inboxPath);
    setOrganizedPath(c.organizedPath);
    setEffectivePath(c.toDeletePath);
    setMessage('Configuración guardada. Las carpetas se crearon si no existían.');
    await loadTrash();
  }

  async function openTrash() {
    setError('');
    try {
      await service.trashOpen();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function emptyTrash() {
    if (!trash) return;
    if (!window.confirm(
      `¿Enviar los ${trash.fileCount} archivo(s) de "Para eliminar" a la Papelera de Windows?\n` +
      'Desde ahí siguen siendo recuperables.'
    )) return;
    setError('');
    try {
      const r = await service.trashEmpty();
      setMessage(`Se enviaron ${r.sent} archivo(s) a la Papelera de Windows.`);
      await loadTrash();
    } catch (err) {
      setError(errorMessage(err));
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

      {message && <Alert color="green" variant="light">{message}</Alert>}
      {error && <Alert color="red" variant="light">{error}</Alert>}

      <form onSubmit={onSubmit}>
        <Stack>
          <TextInput
            label="Carpeta inbox"
            description="Se escanea con TODAS sus subcarpetas (v1.4)"
            placeholder="D:\Medios\Inbox"
            value={inboxPath}
            onChange={(e) => setInboxPath(e.currentTarget.value)}
            required
          />
          <TextInput
            label="Carpeta organizada (raíz de categorías)"
            placeholder="D:\Medios\Organizado"
            value={organizedPath}
            onChange={(e) => setOrganizedPath(e.currentTarget.value)}
            required
          />
          <TextInput
            label="Carpeta 'Para eliminar' (opcional)"
            description={`Vacío = usar el default${effectivePath ? `: ${effectivePath}` : ' (dentro de la organizada)'}`}
            placeholder="Dejar vacío para el default"
            value={toDeletePath}
            onChange={(e) => setToDeletePath(e.currentTarget.value)}
          />
          <Button type="submit" style={{ alignSelf: 'flex-start' }}>Guardar</Button>
        </Stack>
      </form>

      {/* v1.4: gestión de la carpeta "Para eliminar" */}
      {trash && (
        <Card withBorder padding="lg">
          <Stack gap="sm">
            <Group>
              <Title order={4}>🗑 Para eliminar</Title>
              <Badge variant="light" color={trash.fileCount > 0 ? 'orange' : 'gray'}>
                {trash.fileCount} archivo(s)
              </Badge>
            </Group>
            <Text c="dimmed" fz="sm">
              Los elementos que eliminas se mueven aquí (no a la Papelera de Windows). Tú decides
              cuándo borrarlos de verdad: hazlo a mano desde el Explorador, o usa "Vaciar" para
              mandarlos a la Papelera de Windows.
            </Text>
            <Text fz="xs" c="dimmed" style={{ wordBreak: 'break-all' }}>📁 {trash.path}</Text>
            <Group>
              <Button variant="default" onClick={() => void openTrash()}>
                📂 Abrir en el Explorador
              </Button>
              <Button
                variant="light"
                color="red"
                disabled={trash.fileCount === 0}
                onClick={() => void emptyTrash()}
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
