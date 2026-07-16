import { Alert, Button, Card, Group, Stack, Text, TextInput, Title } from '@mantine/core';
import { useState } from 'react';
import type { FormEvent } from 'react';
import { EmojiPicker } from '../../components/EmojiPicker';
import { errorMessage } from '../../lib/apiClient';
import * as service from './categoriesService';
import { useCategories } from './useCategories';

/**
 * RF-08: CRUD de categorías. Cada operación también toca la carpeta física
 * en disco (lo hace el backend). Eliminar solo funciona si la categoría no
 * tiene contenido: el backend responde 409 y aquí se muestra el mensaje.
 *
 * v1.8 (PRD categorías-iconos): cada categoría tiene un emoji elegible con
 * el EmojiPicker, que luego se usa en los botones del panel de clasificar.
 */
export function CategoriesPage() {
  const { categories, loading, reload } = useCategories();
  const [newName, setNewName] = useState('');
  const [newIcon, setNewIcon] = useState<string | null>(null);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [editName, setEditName] = useState('');
  const [editIcon, setEditIcon] = useState<string | null>(null);
  const [error, setError] = useState('');

  async function create(e: FormEvent) {
    e.preventDefault();
    setError('');
    try {
      await service.create(newName.trim(), newIcon);
      setNewName('');
      setNewIcon(null);
      await reload();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function saveRename(id: number) {
    setError('');
    try {
      await service.rename(id, editName.trim(), editIcon);
      setEditingId(null);
      await reload();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function remove(id: number, name: string) {
    if (!window.confirm(`¿Eliminar la categoría "${name}"? (Solo se permite si está vacía)`)) return;
    setError('');
    try {
      await service.remove(id);
      await reload();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  return (
    <Stack>
      <div>
        <Title order={2}>Categorías</Title>
        <Text c="dimmed">
          Cada categoría corresponde a una carpeta física dentro de tu carpeta organizada. El icono
          se muestra en los botones del panel de clasificar.
        </Text>
      </div>

      {error && <Alert color="red" variant="light">{error}</Alert>}

      <form onSubmit={create}>
        <Group>
          <EmojiPicker value={newIcon} onChange={setNewIcon} />
          <TextInput
            placeholder="Nueva categoría (ej. Cocina)"
            value={newName}
            onChange={(e) => setNewName(e.currentTarget.value)}
            required
            style={{ flex: 1 }}
          />
          <Button type="submit">Crear</Button>
        </Group>
      </form>

      {loading ? (
        <Text>Cargando…</Text>
      ) : categories.length === 0 ? (
        <Text c="dimmed">Aún no hay categorías. Crea la primera (ej. Cocina, Trabajo…).</Text>
      ) : (
        <Stack gap="sm">
          {categories.map((c) => (
            <Card key={c.id} withBorder padding="md">
              {editingId === c.id ? (
                <Group>
                  <EmojiPicker value={editIcon} onChange={setEditIcon} />
                  <TextInput
                    value={editName}
                    onChange={(e) => setEditName(e.currentTarget.value)}
                    autoFocus
                    style={{ flex: 1 }}
                  />
                  <Button onClick={() => saveRename(c.id)}>Guardar</Button>
                  <Button variant="default" onClick={() => setEditingId(null)}>Cancelar</Button>
                </Group>
              ) : (
                <Group justify="space-between" wrap="nowrap">
                  <Group gap="sm" wrap="nowrap" style={{ minWidth: 0 }}>
                    <Text fz={22}>{c.icon ?? '📁'}</Text>
                    <div style={{ minWidth: 0 }}>
                      <Text fw={600}>{c.name}</Text>
                      <Text c="dimmed" fz="sm" truncate>
                        {c.itemCount} elemento(s) · {c.folder}
                      </Text>
                    </div>
                  </Group>
                  <Group gap="xs" wrap="nowrap">
                    <Button
                      variant="default"
                      onClick={() => {
                        setEditingId(c.id);
                        setEditName(c.name);
                        setEditIcon(c.icon);
                      }}
                    >
                      Editar
                    </Button>
                    <Button color="red" variant="light" onClick={() => remove(c.id, c.name)}>
                      Eliminar
                    </Button>
                  </Group>
                </Group>
              )}
            </Card>
          ))}
        </Stack>
      )}
    </Stack>
  );
}
