import {
  ActionIcon, Alert, Anchor, Badge, Button, Card, Collapse, Group, Select, Stack, Text, TextInput, Title,
} from '@mantine/core';
import { useDebouncedValue } from '@mantine/hooks';
import { useEffect, useMemo, useState } from 'react';
import { DescripcionInput } from '../../components/DescripcionInput';
import { MediaPreview } from '../../components/MediaPreview';
import { StarRating } from '../../components/StarRating';
import { mensajeDeError } from '../../lib/apiClient';
import { formatFechaCorta } from '../../lib/formatFecha';
import { actualizarDescripcion, listarEtiquetas, obtenerFechaPublicacion } from '../../lib/itemsApi';
import type { Etiqueta, MediaItem } from '../../types';
import { useCategorias } from '../categorias/useCategorias';
import * as service from './bibliotecaService';
import { TextoResaltado } from './TextoResaltado';
import { useBiblioteca } from './useBiblioteca';

const ICONO: Record<string, string> = { link: '🔗', video: '🎬', imagen: '🖼️', archivo: '📄' };

function normalizarTermino(t: string): string {
  return t.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
}

/**
 * RF-11/12/13/15 + v1.1 (PRD búsqueda en biblioteca):
 *  - Búsqueda EN VIVO con debounce de 250 ms (RF-B06): useDebouncedValue de
 *    Mantine espera a que dejes de teclear antes de consultar la API — sin
 *    debounce, cada tecla dispararía una petición.
 *  - Sintaxis: términos AND + #etiquetas exactas, combinable con los filtros
 *    de categoría/estrellas/tipo (RF-B03/B04/B05).
 *  - Chips de etiqueta clicables (RF-B07) y panel de más usadas (RF-B08).
 *  - Resaltado de términos en los resultados (RF-B09).
 *  - Indicador de filtros activos con limpieza individual (PRD 4.4) y
 *    sugerencia en el estado vacío (RF-B10).
 *  - Edición de descripción desde aquí re-sincroniza etiquetas (RF-F06).
 *  - Videos convertidos muestran su URL de origen (RF-L07).
 */
export function BibliotecaPage() {
  const { items, filtros, cargando, cambiarFiltro, recargar } = useBiblioteca();
  const { categorias } = useCategorias();
  const [error, setError] = useState('');
  const [abiertoId, setAbiertoId] = useState<number | null>(null);
  const [reclasifId, setReclasifId] = useState<number | null>(null);
  const [nuevaCategoria, setNuevaCategoria] = useState<string | null>(null);
  const [editandoDescId, setEditandoDescId] = useState<number | null>(null);
  const [descEdicion, setDescEdicion] = useState('');
  const [fechaCargandoId, setFechaCargandoId] = useState<number | null>(null);

  // ── Búsqueda en vivo (RF-B06) ──
  // v1.2 (RF-DUP08): si llegamos con /biblioteca?q=..., la búsqueda arranca
  // pre-llenada — así funciona el "ver en biblioteca" de los links omitidos.
  const [qInput, setQInput] = useState(
    () => new URLSearchParams(window.location.search).get('q') ?? filtros.q ?? ''
  );
  const [qDebounced] = useDebouncedValue(qInput, 250);
  useEffect(() => {
    cambiarFiltro({ q: qDebounced.trim() || undefined });
  }, [qDebounced, cambiarFiltro]);

  // ── Panel de etiquetas más usadas (RF-B08) ──
  const [etiquetas, setEtiquetas] = useState<Etiqueta[]>([]);
  const [panelAbierto, setPanelAbierto] = useState(false);
  useEffect(() => {
    void listarEtiquetas().then(setEtiquetas).catch(() => setEtiquetas([]));
  }, [items]); // se refresca cuando cambian los resultados (ediciones incluidas)

  // Términos de texto de la búsqueda actual (para el resaltado)
  const terminosBusqueda = useMemo(
    () =>
      (filtros.q ?? '')
        .split(' ')
        .filter((t) => t.length > 0 && !t.startsWith('#'))
        .map(normalizarTermino),
    [filtros.q]
  );

  /** RF-B07: clic en un chip agrega `#etiqueta` a la búsqueda actual. */
  function agregarTagABusqueda(display: string) {
    const tag = `#${normalizarTermino(display)}`;
    if (qInput.toLowerCase().includes(tag)) return;
    setQInput((prev) => (prev.trim() ? `${prev.trim()} ${tag}` : tag));
  }

  function quitarTokenDeBusqueda(token: string) {
    setQInput((prev) => prev.split(' ').filter((t) => normalizarTermino(t) !== normalizarTermino(token)).join(' '));
  }

  async function cambiarEstrellas(item: MediaItem, estrellas: number | null) {
    setError('');
    try {
      await service.cambiarEstrellas(item.id, estrellas);
      await recargar();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function reclasificar(item: MediaItem) {
    if (!nuevaCategoria) return;
    setError('');
    try {
      await service.reclasificar(item.id, Number(nuevaCategoria), item.estrellas);
      setReclasifId(null);
      setNuevaCategoria(null);
      await recargar();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function guardarDescripcion(item: MediaItem) {
    setError('');
    try {
      await actualizarDescripcion(item.id, descEdicion.trim() || null);
      setEditandoDescId(null);
      await recargar();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function eliminar(item: MediaItem) {
    const msg =
      item.tipo === 'link'
        ? `¿Eliminar el link "${item.nombre}"?`
        : `¿Mover "${item.nombre}" a la carpeta "Para eliminar"?\nPodrás borrarlo definitivamente tú mismo desde Configuración.`;
    if (!window.confirm(msg)) return;
    setError('');
    try {
      await service.eliminar(item.id);
      await recargar();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function abrirUbicacion(item: MediaItem) {
    setError('');
    try {
      await service.abrirUbicacion(item.id);
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  /** v1.3 — RF-FP04: obtener la fecha de publicación de este elemento. */
  async function obtenerFecha(item: MediaItem) {
    setError('');
    setFechaCargandoId(item.id);
    try {
      const r = await obtenerFechaPublicacion(item.id);
      if (r.estado === 'sin_fecha') setError(`No hay fecha de publicación disponible para "${item.nombre}".`);
      else if (r.estado === 'fallo') setError(`No se pudo consultar la fecha de "${item.nombre}" — reintenta.`);
      await recargar();
    } catch (err) {
      setError(mensajeDeError(err));
    } finally {
      setFechaCargandoId(null);
    }
  }

  // ── Indicador de filtros activos (PRD 4.4) ──
  const filtrosActivos: { etiqueta: string; quitar: () => void }[] = [];
  if (filtros.categoriaId) {
    const nombre = categorias.find((c) => c.id === filtros.categoriaId)?.nombre ?? filtros.categoriaId;
    filtrosActivos.push({ etiqueta: `📁 ${nombre}`, quitar: () => cambiarFiltro({ categoriaId: undefined }) });
  }
  if (filtros.estrellasMin)
    filtrosActivos.push({ etiqueta: `${'★'.repeat(filtros.estrellasMin)}+`, quitar: () => cambiarFiltro({ estrellasMin: undefined }) });
  if (filtros.tipo)
    filtrosActivos.push({ etiqueta: `tipo: ${filtros.tipo}`, quitar: () => cambiarFiltro({ tipo: undefined }) });
  for (const token of (filtros.q ?? '').split(' ').filter(Boolean))
    filtrosActivos.push({ etiqueta: token, quitar: () => quitarTokenDeBusqueda(token) });

  function limpiarTodo() {
    setQInput('');
    cambiarFiltro({ categoriaId: undefined, estrellasMin: undefined, tipo: undefined, q: undefined });
  }

  return (
    <Stack>
      <Title order={2}>Biblioteca</Title>

      {/* v1.1: barra de búsqueda principal (RF-B01) */}
      <TextInput
        size="md"
        placeholder='Buscar… (ej. "salteñas", "#receta", "#receta horno")'
        value={qInput}
        onChange={(e) => setQInput(e.currentTarget.value)}
        leftSection="🔎"
      />

      <Group>
        <Select
          placeholder="Todas las categorías"
          clearable
          data={categorias.map((c) => ({ value: String(c.id), label: c.nombre }))}
          value={filtros.categoriaId ? String(filtros.categoriaId) : null}
          onChange={(v) => cambiarFiltro({ categoriaId: v ? Number(v) : undefined })}
          w={200}
        />
        <Select
          placeholder="Cualquier calificación"
          clearable
          data={[1, 2, 3, 4, 5].map((n) => ({ value: String(n), label: `${'★'.repeat(n)} o más` }))}
          value={filtros.estrellasMin ? String(filtros.estrellasMin) : null}
          onChange={(v) => cambiarFiltro({ estrellasMin: v ? Number(v) : undefined })}
          w={190}
        />
        <Select
          placeholder="Todos los tipos"
          clearable
          data={[
            { value: 'video', label: 'Videos' },
            { value: 'imagen', label: 'Imágenes' },
            { value: 'link', label: 'Links' },
            { value: 'archivo', label: 'Otros archivos' },
          ]}
          value={filtros.tipo ?? null}
          onChange={(v) => cambiarFiltro({ tipo: v ?? undefined })}
          w={170}
        />
        {etiquetas.length > 0 && (
          <Button variant="default" onClick={() => setPanelAbierto(!panelAbierto)}>
            🏷 Etiquetas {panelAbierto ? '▴' : '▾'}
          </Button>
        )}
      </Group>

      {/* v1.1 — RF-B08: etiquetas más usadas con conteo */}
      <Collapse in={panelAbierto}>
        <Card withBorder padding="sm">
          <Group gap="xs">
            {etiquetas.map((e) => (
              <Badge
                key={e.nombre}
                variant="light"
                style={{ cursor: 'pointer', textTransform: 'none' }}
                onClick={() => agregarTagABusqueda(e.display)}
              >
                #{e.display} · {e.conteo}
              </Badge>
            ))}
          </Group>
        </Card>
      </Collapse>

      {/* v1.1 — PRD 4.4: filtros activos con limpieza individual */}
      {filtrosActivos.length > 0 && (
        <Group gap="xs">
          <Text fz="sm" c="dimmed">Filtros:</Text>
          {filtrosActivos.map((f, i) => (
            <Badge
              key={i}
              variant="outline"
              rightSection={<span style={{ cursor: 'pointer' }} onClick={f.quitar}>✕</span>}
              style={{ textTransform: 'none' }}
            >
              {f.etiqueta}
            </Badge>
          ))}
          <Button size="compact-xs" variant="subtle" onClick={limpiarTodo}>Limpiar todo</Button>
        </Group>
      )}

      {error && <Alert color="red" variant="light">{error}</Alert>}

      {cargando ? (
        <Text>Cargando…</Text>
      ) : items.length === 0 ? (
        // v1.1 — RF-B10: estado vacío con sugerencia de ampliar la búsqueda
        <Stack align="flex-start" gap="xs">
          <Text c="dimmed">
            No hay resultados
            {filtros.q ? ` para "${filtros.q}"` : ''}
            {filtros.categoriaId
              ? ` en ${categorias.find((c) => c.id === filtros.categoriaId)?.nombre ?? 'esa categoría'}`
              : ''}.
          </Text>
          {filtros.categoriaId && (filtros.q || filtros.estrellasMin || filtros.tipo) && (
            <Button variant="light" size="xs" onClick={() => cambiarFiltro({ categoriaId: undefined })}>
              ¿Buscar en todas las categorías?
            </Button>
          )}
        </Stack>
      ) : (
        <Stack gap="sm">
          {items.map((item) => (
            <Card key={item.id} withBorder padding="md">
              <Group wrap="nowrap" align="flex-start">
                <Text fz={28}>{ICONO[item.tipo]}</Text>
                <div style={{ flex: 1, minWidth: 0 }}>
                  {item.tipo === 'link' ? (
                    <Anchor href={item.url ?? '#'} target="_blank" rel="noopener noreferrer" style={{ wordBreak: 'break-all' }}>
                      <TextoResaltado texto={item.nombre} terminos={terminosBusqueda} />
                    </Anchor>
                  ) : (
                    <Text fw={600} truncate>
                      <TextoResaltado texto={item.nombre} terminos={terminosBusqueda} />
                    </Text>
                  )}
                  <Text c="dimmed" fz="sm">
                    {item.categoriaNombre}
                    {item.fechaClasificacion ? ` · ${new Date(item.fechaClasificacion).toLocaleDateString()}` : ''}
                    {/* v1.3: fecha de publicación original, distinta de la de clasificación */}
                    {item.fechaPublicacion ? ` · 📅 publicado ${formatFechaCorta(item.fechaPublicacion)}` : ''}
                  </Text>

                  {/* v1.1: descripción con resaltado (RF-B09) */}
                  {item.descripcion && editandoDescId !== item.id && (
                    <Text fz="sm" mt={4} style={{ whiteSpace: 'pre-wrap' }}>
                      <TextoResaltado texto={item.descripcion} terminos={terminosBusqueda} />
                    </Text>
                  )}

                  {/* v1.1: chips de etiquetas clicables (RF-B07) */}
                  {item.etiquetas.length > 0 && (
                    <Group gap={6} mt={6}>
                      {item.etiquetas.map((tag) => (
                        <Badge
                          key={tag}
                          size="sm"
                          variant="light"
                          style={{ cursor: 'pointer', textTransform: 'none' }}
                          onClick={() => agregarTagABusqueda(tag)}
                        >
                          #{tag}
                        </Badge>
                      ))}
                    </Group>
                  )}

                  {/* v1.1 — RF-L07: origen de un video convertido de link */}
                  {item.urlOrigen && (
                    <Text fz="xs" c="dimmed" mt={4}>
                      🔗 origen:{' '}
                      <Anchor href={item.urlOrigen} target="_blank" rel="noopener noreferrer" fz="xs">
                        {item.urlOrigen}
                      </Anchor>
                    </Text>
                  )}
                </div>

                <StarRating valor={item.estrellas} onChange={(v) => void cambiarEstrellas(item, v)} />
                <Group gap="xs" wrap="nowrap">
                  {item.previsualizable && item.tipo !== 'link' && (
                    <Button variant="default" size="xs" onClick={() => setAbiertoId(abiertoId === item.id ? null : item.id)}>
                      {abiertoId === item.id ? 'Cerrar' : 'Ver'}
                    </Button>
                  )}
                  <Button
                    variant="default"
                    size="xs"
                    onClick={() => {
                      setEditandoDescId(editandoDescId === item.id ? null : item.id);
                      setDescEdicion(item.descripcion ?? '');
                    }}
                  >
                    ✏ Descripción
                  </Button>
                  <Button
                    variant="default"
                    size="xs"
                    onClick={() => {
                      setReclasifId(reclasifId === item.id ? null : item.id);
                      setNuevaCategoria(null);
                    }}
                  >
                    Reclasificar
                  </Button>
                  {/* v1.3 — RF-FP04: obtener fecha si hay URL y aún no se tiene */}
                  {(item.url || item.urlOrigen) && !item.fechaPublicacion && (
                    <ActionIcon
                      variant="default"
                      size="lg"
                      loading={fechaCargandoId === item.id}
                      onClick={() => void obtenerFecha(item)}
                      title="Obtener fecha de publicación"
                    >
                      📅
                    </ActionIcon>
                  )}
                  {item.rutaActual && (
                    <ActionIcon variant="default" size="lg" onClick={() => void abrirUbicacion(item)} title="Abrir en el Explorador">
                      📂
                    </ActionIcon>
                  )}
                  <ActionIcon color="red" variant="light" size="lg" onClick={() => void eliminar(item)} title="Eliminar">
                    🗑
                  </ActionIcon>
                </Group>
              </Group>

              {/* v1.1 — RF-F06: editar la descripción re-sincroniza etiquetas */}
              {editandoDescId === item.id && (
                <Stack mt="sm" gap="xs">
                  <DescripcionInput value={descEdicion} onChange={setDescEdicion} minRows={2} />
                  <Group>
                    <Button size="xs" onClick={() => void guardarDescripcion(item)}>Guardar descripción</Button>
                    <Button size="xs" variant="default" onClick={() => setEditandoDescId(null)}>Cancelar</Button>
                  </Group>
                </Stack>
              )}

              {reclasifId === item.id && (
                <Group mt="sm">
                  <Select
                    placeholder="— Nueva categoría —"
                    data={categorias.filter((c) => c.id !== item.categoriaId).map((c) => ({ value: String(c.id), label: c.nombre }))}
                    value={nuevaCategoria}
                    onChange={setNuevaCategoria}
                    w={200}
                  />
                  <Button onClick={() => void reclasificar(item)} disabled={!nuevaCategoria}>Mover</Button>
                </Group>
              )}

              {abiertoId === item.id && (
                <div style={{ marginTop: 12 }}>
                  <MediaPreview item={item} />
                </div>
              )}
            </Card>
          ))}
        </Stack>
      )}
    </Stack>
  );
}
