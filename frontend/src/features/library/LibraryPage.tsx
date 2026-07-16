import {
  ActionIcon, Alert, Anchor, Badge, Button, Card, Collapse, Group, Select, Stack, Text, TextInput, Title,
} from '@mantine/core';
import { useDebouncedValue } from '@mantine/hooks';
import { useEffect, useMemo, useState } from 'react';
import { DescriptionInput } from '../../components/DescriptionInput';
import { MediaPreview } from '../../components/MediaPreview';
import { StarRating } from '../../components/StarRating';
import { errorMessage } from '../../lib/apiClient';
import { formatShortDate } from '../../lib/formatDate';
import { updateDescription, listTags, getPublishedDate } from '../../lib/itemsApi';
import type { Tag, MediaItem } from '../../types';
import { useCategories } from '../categories/useCategories';
import * as service from './libraryService';
import { HighlightedText } from './HighlightedText';
import { useLibrary } from './useLibrary';

const ICON: Record<string, string> = { link: '🔗', video: '🎬', image: '🖼️', file: '📄' };

function normalizeTerm(t: string): string {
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
 *  - Indicador de filters activos con limpieza individual (PRD 4.4) y
 *    sugerencia en el estado vacío (RF-B10).
 *  - Edición de descripción desde aquí re-sincroniza etiquetas (RF-F06).
 *  - Videos convertidos muestran su URL de origen (RF-L07).
 */
export function LibraryPage() {
  const { items, filters, loading, changeFilter, reload } = useLibrary();
  const { categories } = useCategories();
  const [error, setError] = useState('');
  const [openId, setOpenId] = useState<number | null>(null);
  const [reclassifyId, setReclassifyId] = useState<number | null>(null);
  const [newCategory, setNewCategory] = useState<string | null>(null);
  const [editingDescId, setEditingDescId] = useState<number | null>(null);
  const [descDraft, setDescDraft] = useState('');
  const [dateLoadingId, setDateLoadingId] = useState<number | null>(null);

  // ── Búsqueda en vivo (RF-B06) ──
  // v1.2 (RF-DUP08): si llegamos con /biblioteca?q=..., la búsqueda arranca
  // pre-llenada — así funciona el "ver en biblioteca" de los links omitidos.
  const [qInput, setQInput] = useState(
    () => new URLSearchParams(window.location.search).get('q') ?? filters.q ?? ''
  );
  const [qDebounced] = useDebouncedValue(qInput, 250);
  useEffect(() => {
    changeFilter({ q: qDebounced.trim() || undefined });
  }, [qDebounced, changeFilter]);

  // ── Panel de etiquetas más usadas (RF-B08) ──
  const [tags, setTags] = useState<Tag[]>([]);
  const [panelOpen, setPanelOpen] = useState(false);
  useEffect(() => {
    void listTags().then(setTags).catch(() => setTags([]));
  }, [items]); // se refresca cuando cambian los resultados (ediciones incluidas)

  // Términos de texto de la búsqueda actual (para el resaltado)
  const searchTerms = useMemo(
    () =>
      (filters.q ?? '')
        .split(' ')
        .filter((t) => t.length > 0 && !t.startsWith('#'))
        .map(normalizeTerm),
    [filters.q]
  );

  /** RF-B07: clic en un chip agrega `#etiqueta` a la búsqueda actual. */
  function addTagToSearch(display: string) {
    const tag = `#${normalizeTerm(display)}`;
    if (qInput.toLowerCase().includes(tag)) return;
    setQInput((prev) => (prev.trim() ? `${prev.trim()} ${tag}` : tag));
  }

  function removeSearchToken(token: string) {
    setQInput((prev) => prev.split(' ').filter((t) => normalizeTerm(t) !== normalizeTerm(token)).join(' '));
  }

  async function changeStars(item: MediaItem, stars: number | null) {
    setError('');
    try {
      await service.changeStars(item.id, stars);
      await reload();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function reclassify(item: MediaItem) {
    if (!newCategory) return;
    setError('');
    try {
      await service.reclassify(item.id, Number(newCategory), item.stars);
      setReclassifyId(null);
      setNewCategory(null);
      await reload();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function saveDescription(item: MediaItem) {
    setError('');
    try {
      await updateDescription(item.id, descDraft.trim() || null);
      setEditingDescId(null);
      await reload();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function remove(item: MediaItem) {
    const msg =
      item.type === 'link'
        ? `¿Eliminar el link "${item.name}"?`
        : `¿Mover "${item.name}" a la carpeta "Para eliminar"?\nPodrás borrarlo definitivamente tú mismo desde Configuración.`;
    if (!window.confirm(msg)) return;
    setError('');
    try {
      await service.remove(item.id);
      await reload();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function openLocation(item: MediaItem) {
    setError('');
    try {
      await service.openLocation(item.id);
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  /** v1.3 — RF-FP04: obtener la fecha de publicación de este elemento. */
  async function fetchDate(item: MediaItem) {
    setError('');
    setDateLoadingId(item.id);
    try {
      const r = await getPublishedDate(item.id);
      if (r.status === 'no_date') setError(`No hay fecha de publicación disponible para "${item.name}".`);
      else if (r.status === 'failed') setError(`No se pudo consultar la fecha de "${item.name}" — reintenta.`);
      await reload();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setDateLoadingId(null);
    }
  }

  // ── Indicador de filters activos (PRD 4.4) ──
  const activeFilters: { label: string; clear: () => void }[] = [];
  if (filters.categoryId) {
    const name = categories.find((c) => c.id === filters.categoryId)?.name ?? filters.categoryId;
    activeFilters.push({ label: `📁 ${name}`, clear: () => changeFilter({ categoryId: undefined }) });
  }
  if (filters.minStars)
    activeFilters.push({ label: `${'★'.repeat(filters.minStars)}+`, clear: () => changeFilter({ minStars: undefined }) });
  if (filters.type)
    activeFilters.push({ label: `tipo: ${filters.type}`, clear: () => changeFilter({ type: undefined }) });
  for (const token of (filters.q ?? '').split(' ').filter(Boolean))
    activeFilters.push({ label: token, clear: () => removeSearchToken(token) });

  function clearAll() {
    setQInput('');
    changeFilter({ categoryId: undefined, minStars: undefined, type: undefined, q: undefined });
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
          data={categories.map((c) => ({ value: String(c.id), label: c.name }))}
          value={filters.categoryId ? String(filters.categoryId) : null}
          onChange={(v) => changeFilter({ categoryId: v ? Number(v) : undefined })}
          w={200}
        />
        <Select
          placeholder="Cualquier calificación"
          clearable
          data={[1, 2, 3, 4, 5].map((n) => ({ value: String(n), label: `${'★'.repeat(n)} o más` }))}
          value={filters.minStars ? String(filters.minStars) : null}
          onChange={(v) => changeFilter({ minStars: v ? Number(v) : undefined })}
          w={190}
        />
        <Select
          placeholder="Todos los tipos"
          clearable
          data={[
            { value: 'video', label: 'Videos' },
            { value: 'image', label: 'Imágenes' },
            { value: 'link', label: 'Links' },
            { value: 'file', label: 'Otros archivos' },
          ]}
          value={filters.type ?? null}
          onChange={(v) => changeFilter({ type: v ?? undefined })}
          w={170}
        />
        {tags.length > 0 && (
          <Button variant="default" onClick={() => setPanelOpen(!panelOpen)}>
            🏷 Etiquetas {panelOpen ? '▴' : '▾'}
          </Button>
        )}
      </Group>

      {/* v1.1 — RF-B08: etiquetas más usadas con conteo */}
      <Collapse in={panelOpen}>
        <Card withBorder padding="sm">
          <Group gap="xs">
            {tags.map((e) => (
              <Badge
                key={e.name}
                variant="light"
                style={{ cursor: 'pointer', textTransform: 'none' }}
                onClick={() => addTagToSearch(e.display)}
              >
                #{e.display} · {e.count}
              </Badge>
            ))}
          </Group>
        </Card>
      </Collapse>

      {/* v1.1 — PRD 4.4: filters activos con limpieza individual */}
      {activeFilters.length > 0 && (
        <Group gap="xs">
          <Text fz="sm" c="dimmed">Filtros:</Text>
          {activeFilters.map((f, i) => (
            <Badge
              key={i}
              variant="outline"
              rightSection={<span style={{ cursor: 'pointer' }} onClick={f.clear}>✕</span>}
              style={{ textTransform: 'none' }}
            >
              {f.label}
            </Badge>
          ))}
          <Button size="compact-xs" variant="subtle" onClick={clearAll}>Limpiar todo</Button>
        </Group>
      )}

      {error && <Alert color="red" variant="light">{error}</Alert>}

      {loading ? (
        <Text>Cargando…</Text>
      ) : items.length === 0 ? (
        // v1.1 — RF-B10: estado vacío con sugerencia de ampliar la búsqueda
        <Stack align="flex-start" gap="xs">
          <Text c="dimmed">
            No hay resultados
            {filters.q ? ` para "${filters.q}"` : ''}
            {filters.categoryId
              ? ` en ${categories.find((c) => c.id === filters.categoryId)?.name ?? 'esa categoría'}`
              : ''}.
          </Text>
          {filters.categoryId && (filters.q || filters.minStars || filters.type) && (
            <Button variant="light" size="xs" onClick={() => changeFilter({ categoryId: undefined })}>
              ¿Buscar en todas las categorías?
            </Button>
          )}
        </Stack>
      ) : (
        <Stack gap="sm">
          {items.map((item) => (
            <Card key={item.id} withBorder padding="md">
              <Group wrap="nowrap" align="flex-start">
                <Text fz={28}>{ICON[item.type]}</Text>
                <div style={{ flex: 1, minWidth: 0 }}>
                  {item.type === 'link' ? (
                    <Anchor href={item.url ?? '#'} target="_blank" rel="noopener noreferrer" style={{ wordBreak: 'break-all' }}>
                      <HighlightedText text={item.name} terms={searchTerms} />
                    </Anchor>
                  ) : (
                    <Text fw={600} truncate>
                      <HighlightedText text={item.name} terms={searchTerms} />
                    </Text>
                  )}
                  <Text c="dimmed" fz="sm">
                    {item.categoryName}
                    {item.classifiedAt ? ` · ${new Date(item.classifiedAt).toLocaleDateString()}` : ''}
                    {/* v1.3: fecha de publicación original, distinta de la de clasificación */}
                    {item.publishedAt ? ` · 📅 publicado ${formatShortDate(item.publishedAt)}` : ''}
                  </Text>

                  {/* v1.1: descripción con resaltado (RF-B09) */}
                  {item.description && editingDescId !== item.id && (
                    <Text fz="sm" mt={4} style={{ whiteSpace: 'pre-wrap' }}>
                      <HighlightedText text={item.description} terms={searchTerms} />
                    </Text>
                  )}

                  {/* v1.1: chips de etiquetas clicables (RF-B07) */}
                  {item.tags.length > 0 && (
                    <Group gap={6} mt={6}>
                      {item.tags.map((tag) => (
                        <Badge
                          key={tag}
                          size="sm"
                          variant="light"
                          style={{ cursor: 'pointer', textTransform: 'none' }}
                          onClick={() => addTagToSearch(tag)}
                        >
                          #{tag}
                        </Badge>
                      ))}
                    </Group>
                  )}

                  {/* v1.1 — RF-L07: origen de un video convertido de link */}
                  {item.sourceUrl && (
                    <Text fz="xs" c="dimmed" mt={4}>
                      🔗 origen:{' '}
                      <Anchor href={item.sourceUrl} target="_blank" rel="noopener noreferrer" fz="xs">
                        {item.sourceUrl}
                      </Anchor>
                    </Text>
                  )}
                </div>

                <StarRating value={item.stars} onChange={(v) => void changeStars(item, v)} />
                <Group gap="xs" wrap="nowrap">
                  {item.previewable && item.type !== 'link' && (
                    <Button variant="default" size="xs" onClick={() => setOpenId(openId === item.id ? null : item.id)}>
                      {openId === item.id ? 'Cerrar' : 'Ver'}
                    </Button>
                  )}
                  <Button
                    variant="default"
                    size="xs"
                    onClick={() => {
                      setEditingDescId(editingDescId === item.id ? null : item.id);
                      setDescDraft(item.description ?? '');
                    }}
                  >
                    ✏ Descripción
                  </Button>
                  <Button
                    variant="default"
                    size="xs"
                    onClick={() => {
                      setReclassifyId(reclassifyId === item.id ? null : item.id);
                      setNewCategory(null);
                    }}
                  >
                    Reclasificar
                  </Button>
                  {/* v1.3 — RF-FP04: obtener fecha si hay URL y aún no se tiene */}
                  {(item.url || item.sourceUrl) && !item.publishedAt && (
                    <ActionIcon
                      variant="default"
                      size="lg"
                      loading={dateLoadingId === item.id}
                      onClick={() => void fetchDate(item)}
                      title="Obtener fecha de publicación"
                    >
                      📅
                    </ActionIcon>
                  )}
                  {item.currentPath && (
                    <ActionIcon variant="default" size="lg" onClick={() => void openLocation(item)} title="Abrir en el Explorador">
                      📂
                    </ActionIcon>
                  )}
                  <ActionIcon color="red" variant="light" size="lg" onClick={() => void remove(item)} title="Eliminar">
                    🗑
                  </ActionIcon>
                </Group>
              </Group>

              {/* v1.1 — RF-F06: editar la descripción re-sincroniza etiquetas */}
              {editingDescId === item.id && (
                <Stack mt="sm" gap="xs">
                  <DescriptionInput value={descDraft} onChange={setDescDraft} minRows={2} />
                  <Group>
                    <Button size="xs" onClick={() => void saveDescription(item)}>Guardar descripción</Button>
                    <Button size="xs" variant="default" onClick={() => setEditingDescId(null)}>Cancelar</Button>
                  </Group>
                </Stack>
              )}

              {reclassifyId === item.id && (
                <Group mt="sm">
                  <Select
                    placeholder="— Nueva categoría —"
                    data={categories.filter((c) => c.id !== item.categoryId).map((c) => ({ value: String(c.id), label: c.name }))}
                    value={newCategory}
                    onChange={setNewCategory}
                    w={200}
                  />
                  <Button onClick={() => void reclassify(item)} disabled={!newCategory}>Mover</Button>
                </Group>
              )}

              {openId === item.id && (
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
