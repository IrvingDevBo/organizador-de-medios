import { Alert, Button, Card, Group, Stack, Text, TextInput, Title } from '@mantine/core';
import { useState } from 'react';
import type { FormEvent } from 'react';
import { EmojiPicker } from '../../components/EmojiPicker';
import { mensajeDeError } from '../../lib/apiClient';
import * as service from './categoriasService';
import { useCategorias } from './useCategorias';

/**
 * RF-08: CRUD de categorías. Cada operación también toca la carpeta física
 * en disco (lo hace el backend). Eliminar solo funciona si la categoría no
 * tiene contenido: el backend responde 409 y aquí se muestra el mensaje.
 *
 * v1.8 (PRD categorías-iconos): cada categoría tiene un emoji elegible con
 * el EmojiPicker, que luego se usa en los botones del panel de clasificar.
 */
export function CategoriasPage() {
  const { categorias, cargando, recargar } = useCategorias();
  const [nombreNuevo, setNombreNuevo] = useState('');
  const [iconoNuevo, setIconoNuevo] = useState<string | null>(null);
  const [editandoId, setEditandoId] = useState<number | null>(null);
  const [nombreEdicion, setNombreEdicion] = useState('');
  const [iconoEdicion, setIconoEdicion] = useState<string | null>(null);
  const [error, setError] = useState('');

  async function crear(e: FormEvent) {
    e.preventDefault();
    setError('');
    try {
      await service.crear(nombreNuevo.trim(), iconoNuevo);
      setNombreNuevo('');
      setIconoNuevo(null);
      await recargar();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function guardarRenombre(id: number) {
    setError('');
    try {
      await service.renombrar(id, nombreEdicion.trim(), iconoEdicion);
      setEditandoId(null);
      await recargar();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function eliminar(id: number, nombre: string) {
    if (!window.confirm(`¿Eliminar la categoría "${nombre}"? (Solo se permite si está vacía)`)) return;
    setError('');
    try {
      await service.eliminar(id);
      await recargar();
    } catch (err) {
      setError(mensajeDeError(err));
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

      <form onSubmit={crear}>
        <Group>
          <EmojiPicker value={iconoNuevo} onChange={setIconoNuevo} />
          <TextInput
            placeholder="Nueva categoría (ej. Cocina)"
            value={nombreNuevo}
            onChange={(e) => setNombreNuevo(e.currentTarget.value)}
            required
            style={{ flex: 1 }}
          />
          <Button type="submit">Crear</Button>
        </Group>
      </form>

      {cargando ? (
        <Text>Cargando…</Text>
      ) : categorias.length === 0 ? (
        <Text c="dimmed">Aún no hay categorías. Crea la primera (ej. Cocina, Trabajo…).</Text>
      ) : (
        <Stack gap="sm">
          {categorias.map((c) => (
            <Card key={c.id} withBorder padding="md">
              {editandoId === c.id ? (
                <Group>
                  <EmojiPicker value={iconoEdicion} onChange={setIconoEdicion} />
                  <TextInput
                    value={nombreEdicion}
                    onChange={(e) => setNombreEdicion(e.currentTarget.value)}
                    autoFocus
                    style={{ flex: 1 }}
                  />
                  <Button onClick={() => guardarRenombre(c.id)}>Guardar</Button>
                  <Button variant="default" onClick={() => setEditandoId(null)}>Cancelar</Button>
                </Group>
              ) : (
                <Group justify="space-between" wrap="nowrap">
                  <Group gap="sm" wrap="nowrap" style={{ minWidth: 0 }}>
                    <Text fz={22}>{c.icono ?? '📁'}</Text>
                    <div style={{ minWidth: 0 }}>
                      <Text fw={600}>{c.nombre}</Text>
                      <Text c="dimmed" fz="sm" truncate>
                        {c.cantidadItems} elemento(s) · {c.carpeta}
                      </Text>
                    </div>
                  </Group>
                  <Group gap="xs" wrap="nowrap">
                    <Button
                      variant="default"
                      onClick={() => {
                        setEditandoId(c.id);
                        setNombreEdicion(c.nombre);
                        setIconoEdicion(c.icono);
                      }}
                    >
                      Editar
                    </Button>
                    <Button color="red" variant="light" onClick={() => eliminar(c.id, c.nombre)}>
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
