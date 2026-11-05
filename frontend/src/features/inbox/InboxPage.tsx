import {
  Alert, Badge, Button, Card, Center, Grid, Group, Progress, ScrollArea, SegmentedControl, Stack,
  Switch, Text, Title, Tooltip,
} from '@mantine/core';
import { memo, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import type { MediaItem } from '../../types';
import { DescriptionInput } from '../../components/DescriptionInput';
import { MediaPreview } from '../../components/MediaPreview';
import { StarRating } from '../../components/StarRating';
import { errorMessage } from '../../lib/apiClient';
import { convertToVideo } from '../../lib/itemsApi';
import { useVideoDownload } from '../../lib/useVideoDownload';
import { useCategories } from '../categories/useCategories';
import * as service from './inboxService';
import { ItemHeaderBar } from './ItemHeaderBar';
import { LinkPreviewPanel } from './LinkPreviewPanel';
import { useInbox } from './useInbox';

const ICON: Record<string, string> = { link: '🔗', video: '🎬', image: '🖼️', file: '📄' };

/**
 * Flujo central del PRD (7.1): revisar el inbox elemento por elemento,
 * asignar categoría (obligatoria) + estrellas (opcional) y confirmar.
 *
 * v1.1:
 *  - Campo de descripción con hashtags y dictado (PRD formato híbrido).
 *  - Para links, botón "Agregar video" (PRD link→video): se elige el archivo
 *    descargado manualmente, se previsualiza SIN subir nada (objectURL local)
 *    y recién al confirmar se sube y convierte. "Quitar video" y cancelar no
 *    dejan ningún efecto (casos borde del PRD).
 */
export function InboxPage() {
  const { items, current, index, loading, reload, removeCurrent, skip, goTo } = useInbox();
  const { categories } = useCategories();

  const [categoryId, setCategoryId] = useState<string | null>(null);
  const [stars, setStars] = useState<number | null>(null);
  const [description, setDescription] = useState('');
  const [attachedVideo, setAttachedVideo] = useState<File | null>(null);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);

  // v1.8 — preferencias de UI (localStorage, no BD: son de interfaz).
  const [quick, setQuick] = useState(() => localStorage.getItem('classify_quick') === '1');
  const [order, setOrder] = useState<'alphabetical' | 'mostused'>(
    () => (localStorage.getItem('classify_order') as 'alphabetical' | 'mostused') || 'alphabetical'
  );
  useEffect(() => { localStorage.setItem('classify_quick', quick ? '1' : '0'); }, [quick]);
  useEffect(() => { localStorage.setItem('classify_order', order); }, [order]);

  // Orden estable por defecto (alfabético = memoria muscular); "más usadas"
  // usa el conteo que ya trae cada categoría — sin backend nuevo (RF-IC07).
  const sortedCategories = useMemo(() => {
    const copy = [...categories];
    copy.sort(order === 'mostused'
      ? (a, b) => b.itemCount - a.itemCount || a.name.localeCompare(b.name)
      : (a, b) => a.name.localeCompare(b.name));
    return copy;
  }, [categories, order]);

  const isVideo = current?.type === 'video';
  const quickActive = quick && isVideo; // el modo rápido SOLO aplica a videos (RF-IC05/06)

  // v1.2 — PRD descarga directa: al terminar con éxito, el elemento ya no
  // es un link del inbox → se quita de la cola y se limpia el formulario.
  const download = useVideoDownload(() => {
    removeCurrent();
    resetForm();
  });

  // URL local del video adjunto: el navegador reproduce el archivo elegido
  // directamente desde disco, sin subirlo todavía (RF-L03).
  const videoUrl = useMemo(
    () => (attachedVideo ? URL.createObjectURL(attachedVideo) : null),
    [attachedVideo]
  );
  useEffect(() => () => { if (videoUrl) URL.revokeObjectURL(videoUrl); }, [videoUrl]);

  // Al cambiar de elemento, el adjunto y el formulario se descartan
  useEffect(() => {
    setAttachedVideo(null);
    setCategoryId(null);
    setStars(null);
    setDescription('');
    setError('');
  }, [current?.id]);

  function resetForm() {
    setCategoryId(null);
    setStars(null);
    setDescription('');
    setAttachedVideo(null);
    setError('');
  }

  // v1.8: catIdParam permite clasificar con una categoría explícita (modo
  // rápido: el clic en el botón manda la categoría); sin él usa la seleccionada.
  async function classify(catIdParam?: number) {
    if (!current) return;
    const catId = catIdParam ?? (categoryId ? Number(categoryId) : null);
    if (!catId) {
      setError('Elige una categoría (es obligatoria).');
      return;
    }
    setBusy(true);
    setError('');
    try {
      const desc = description.trim() || null;
      if (current.type === 'link' && attachedVideo) {
        // PRD link→video: subir + convertir + clasificar en una sola operación
        await convertToVideo(current.id, attachedVideo, catId, stars, desc);
      } else {
        await service.classify(current.id, catId, stars, desc);
      }
      removeCurrent();
      resetForm();
    } catch (err) {
      setError(errorMessage(err));
      if (String(errorMessage(err)).includes('faltante')) await reload();
    } finally {
      setBusy(false);
    }
  }

  // v1.8 — clic en un botón de categoría: en modo rápido (video) clasifica al
  // instante (RF-IC05); en modo normal solo la selecciona hasta pulsar Clasificar.
  function onClickCategory(catId: number) {
    if (quickActive) void classify(catId);
    else setCategoryId(String(catId));
  }

  async function leavePending() {
    if (!current) return;
    setBusy(true);
    setError('');
    try {
      await service.markPending(current.id);
      removeCurrent();
      resetForm();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  async function remove() {
    if (!current) return;
    const msg =
      current.type === 'link'
        ? `¿Eliminar el link "${current.name}"?`
        : `¿Mover "${current.name}" a la carpeta "Para eliminar"?\nPodrás borrarlo definitivamente tú mismo desde Configuración.`;
    if (!window.confirm(msg)) return;
    setBusy(true);
    setError('');
    try {
      await service.remove(current.id);
      removeCurrent();
      resetForm();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  function onSelectVideo(file: File | null) {
    setError('');
    setAttachedVideo(file);
  }

  if (loading) return <Text>Escaneando inbox…</Text>;

  if (items.length === 0) {
    return (
      <Stack>
        <Title order={2}>Inbox</Title>
        <Center mih="50vh">
          <Stack align="center" gap="sm">
            <Text fz={56}>🎉</Text>
            <Text fw={600}>¡Inbox a cero! No hay nada pendiente de revisar.</Text>
            <Text c="dimmed" ta="center">
              Deja archivos en tu carpeta inbox o agrega <Link to="/links">links</Link>, y vuelve a
              escanear.
            </Text>
            <Button onClick={() => void reload()}>Volver a escanear</Button>
          </Stack>
        </Center>
      </Stack>
    );
  }

  const isLinkWithVideo = current?.type === 'link' && attachedVideo !== null;

  return (
    <Stack>
      <Group>
        <Title order={2}>Inbox</Title>
        <Badge size="lg" variant="light">{index + 1} de {items.length}</Badge>
        <Button variant="default" size="xs" onClick={() => void reload()} ml="auto">
          Reescanear
        </Button>
      </Group>

      <Grid align="flex-start">
        <Grid.Col span={{ base: 12, md: 8 }}>
          <Card withBorder padding="md">
            <Stack>
              {/* v1.11 (A1/A4, B1): barra única encima del visor, igual para
                  los tres tipos y en los dos modos de clasificación. */}
              {current && (
                <ItemHeaderBar item={current} onRemove={() => void remove()} disabled={busy} />
              )}

              {isLinkWithVideo ? (
                // RF-L03: la vista del link se reemplaza por el reproductor
                // del archivo elegido, para verificar que es el correcto.
                <>
                  <video
                    src={videoUrl!}
                    controls
                    autoPlay
                    style={{ width: '100%', maxHeight: '55vh', borderRadius: 8, background: '#000' }}
                  />
                  <Alert variant="light" color="blue" p="xs">
                    <Text fz="sm">
                      <b>Origen:</b>{' '}
                      <a href={current!.url ?? '#'} target="_blank" rel="noopener noreferrer">
                        {current!.url}
                      </a>
                    </Text>
                    <Text fz="xs" c="dimmed">
                      Al clasificar, el video se guardará en la carpeta de la categoría y este link
                      pasará a ser un video (la URL se conserva como origen). El archivo original
                      seguirá donde lo descargaste.
                    </Text>
                  </Alert>
                </>
              ) : (
                current && <MediaPreview key={current.id} item={current} />
              )}
              {current && (
                <Text c="dimmed" fz="sm" style={{ wordBreak: 'break-all' }}>
                  {ICON[current.type]} {isLinkWithVideo ? attachedVideo!.name : current.name}
                </Text>
              )}

              {/* v1.11 (C1) — Preview automática del link. No se muestra si ya
                  se adjuntó un video: entonces el visor ES el video y lo que
                  hay que verificar es el archivo, no el link de origen.
                  La `key` fuerza un componente nuevo por item: sin ella, React
                  reutilizaría el mismo y se vería la preview del link anterior
                  mientras carga la del actual.

                  Va prefijada ("preview-…") y no el id pelado: MediaPreview,
                  su HERMANO en este mismo Stack, ya usa key={current.id}, y
                  dos hermanos con la misma key son un error de React (la
                  consola lo gritó al navegar el inbox: "two children with the
                  same key"). Las keys solo tienen que ser únicas ENTRE
                  HERMANOS, y estos dos lo son. */}
              {current?.type === 'link' && !isLinkWithVideo && (
                <LinkPreviewPanel key={`preview-${current.id}`} itemId={current.id} />
              )}

              {/* v1.9 — categorías en horizontal BAJO el video (optimiza el
                  recorrido ojo→mouse: ves el contenido y tocas justo abajo).
                  El Group con wrap se acomoda solo al ancho de la pantalla. */}
              <div>
                <Group justify="space-between" mb={6} wrap="wrap" gap="xs">
                  <Group gap="md" wrap="nowrap">
                    <Text fz="sm" c="dimmed">Categoría *</Text>
                    {/* RF-IC04/06: toggle solo modificable con un video en pantalla */}
                    <Tooltip
                      label={
                        isVideo
                          ? 'Con un video: tocar una categoría lo clasifica al instante, sin estrellas ni descripción'
                          : 'Solo se puede activar con un video en pantalla'
                      }
                    >
                      <div style={{ width: 'fit-content' }}>
                        <Switch
                          checked={quick}
                          onChange={(e) => setQuick(e.currentTarget.checked)}
                          disabled={!isVideo}
                          label="⚡ Clasificación rápida"
                          size="sm"
                        />
                      </div>
                    </Tooltip>
                  </Group>
                  {/* v1.11: el Eliminar que la v1.9 puso aquí para el modo
                      rápido se fue a la barra de arriba, que ya está siempre
                      visible en todos los tipos y modos (A1/A4). */}
                  {categories.length > 1 && (
                    <SegmentedControl
                      size="xs"
                      value={order}
                      onChange={(v) => setOrder(v as 'alphabetical' | 'mostused')}
                      data={[
                        { value: 'alphabetical', label: 'A-Z' },
                        { value: 'mostused', label: 'Más usadas' },
                      ]}
                    />
                  )}
                </Group>
                {categories.length === 0 ? (
                  <Text c="dimmed" fz="sm">
                    No tienes categorías aún. <Link to="/categories">Crea una</Link> primero.
                  </Text>
                ) : (
                  <Group gap="xs">
                    {sortedCategories.map((c) => (
                      <Button
                        key={c.id}
                        size="sm"
                        variant={categoryId === String(c.id) ? 'filled' : 'default'}
                        color={categoryId === String(c.id) ? 'blue' : 'gray'}
                        onClick={() => onClickCategory(c.id)}
                        disabled={busy}
                        title={c.name}
                        leftSection={<span style={{ fontSize: 16 }}>{c.icon ?? '📁'}</span>}
                      >
                        {c.name}
                      </Button>
                    ))}
                  </Group>
                )}
                {quickActive && (
                  <Text fz="xs" c="teal" mt={4}>
                    Modo rápido activo: toca una categoría para clasificar al instante, o 🗑 para descartar.
                  </Text>
                )}
              </div>
            </Stack>
          </Card>
        </Grid.Col>

        <Grid.Col span={{ base: 12, md: 4 }}>
          <Card withBorder padding="md">
            <Stack>
              <Title order={4}>Clasificar</Title>
              {error && <Alert color="red" variant="light">{error}</Alert>}

              {/* v1.9: las categorías, el orden y el toggle rápido se movieron
                  BAJO el video (columna izquierda) para optimizar el espacio;
                  este panel conserva estrellas, descripción y acciones. */}

              <div>
                <Text fz="sm" c="dimmed" mb={4}>Estrellas (opcional)</Text>
                <StarRating value={stars} onChange={setStars} />
              </div>

              <DescriptionInput value={description} onChange={setDescription} />

              {/* v1.2 — PRD descarga directa: progreso/cancelar (RF-D03) */}
              {download.active && download.status?.itemId === current?.id && (
                <Group gap="sm">
                  <Progress value={download.status!.percent} style={{ flex: 1 }} animated />
                  <Text fz="sm" c="dimmed">{download.status!.message}</Text>
                  <Button size="xs" variant="default" onClick={() => void download.cancel()}>
                    Cancelar
                  </Button>
                </Group>
              )}

              {/* v1.2 — RF-D07: fallo con salidas claras; la clasificación queda en pantalla */}
              {download.status?.phase === 'error' && download.status.itemId === current?.id && (
                <Alert color="orange" variant="light" withCloseButton onClose={download.clearError}>
                  <Text fz="sm" fw={600}>{download.status.message}</Text>
                  {download.status.reason && <Text fz="sm">{download.status.reason}</Text>}
                  <Text fz="xs" c="dimmed" mt={4}>
                    Puedes reintentar, agregar el video manualmente, o clasificarlo como link.
                  </Text>
                  <Button
                    size="compact-xs"
                    variant="light"
                    mt={6}
                    onClick={() => {
                      download.clearError();
                      void download.start(current!.id, Number(categoryId), stars, description.trim() || null);
                    }}
                  >
                    🔄 Reintentar
                  </Button>
                </Alert>
              )}
              {download.startError && <Alert color="red" variant="light">{download.startError}</Alert>}

              {/* v1.1 — RF-L01: agregar/quitar video, solo para links */}
              {current?.type === 'link' && (
                attachedVideo ? (
                  <Button variant="default" onClick={() => onSelectVideo(null)}>
                    ✖ Quitar video (volver al link)
                  </Button>
                ) : (
                  <Group grow>
                    {/* v1.2 — RF-D01: descarga directa, exige categoría y motor */}
                    <Tooltip
                      label={
                        !download.engine?.available
                          ? download.engine?.message ?? 'Motor de descarga no disponible.'
                          : !categoryId
                            ? 'Elige una categoría primero'
                            : 'Descargar el video de la URL y guardarlo clasificado'
                      }
                    >
                      <Button
                        variant="light"
                        color="teal"
                        disabled={!categoryId || !download.engine?.available || download.active}
                        onClick={() =>
                          void download.start(current!.id, Number(categoryId), stars, description.trim() || null)
                        }
                      >
                        ⬇ Descargar y guardar
                      </Button>
                    </Tooltip>
                    <Button variant="light" component="label" disabled={download.active}>
                      🎬 Agregar video
                      <input
                        type="file"
                        hidden
                        accept="video/mp4,video/webm,video/quicktime,.mp4,.webm,.mov"
                        onChange={(e) => onSelectVideo(e.currentTarget.files?.[0] ?? null)}
                      />
                    </Button>
                  </Group>
                )
              )}

              {/* v1.8: en modo rápido la clasificación se dispara al tocar la
                  categoría, así que el botón grande sería redundante. */}
              {!quickActive && (
                <Button size="md" onClick={() => void classify()} loading={busy} fullWidth>
                  {isLinkWithVideo
                    ? '✔ Convertir en video y clasificar'
                    : `✔ Clasificar${current?.type !== 'link' ? ' y mover' : ''}`}
                </Button>
              )}

              <Group grow>
                <Button variant="default" onClick={skip} disabled={busy}>⏭ Saltar</Button>
                {current?.type === 'link' && (
                  <Button variant="default" onClick={() => void leavePending()} disabled={busy}>
                    🕓 Pendiente
                  </Button>
                )}
              </Group>
              {/* v1.11: Eliminar se mudó a la barra encima del visor (A1).
                  Estaba aquí abajo, lejos del contenido que se está mirando. */}
            </Stack>
          </Card>
        </Grid.Col>
      </Grid>

      <InboxStrip items={items} index={index} goTo={goTo} />
    </Stack>
  );
}

/**
 * v1.6 — FIX DE RENDIMIENTO (encontrado con datos reales: ~2.000 items).
 *
 * CONCEPTO: React.memo + ventana de renderizado.
 * QUÉ pasaba: el texto de la descripción es estado de InboxPage, así que
 * CADA TECLA re-renderizaba la página entera — incluida esta tira, que
 * dibujaba un botón por CADA item del inbox (~2.000 botones por tecla).
 * Con los 5 items de las pruebas era imperceptible; con datos reales, no.
 *
 * Dos arreglos complementarios:
 *  1. React.memo: este componente solo se re-renderiza si cambian sus props
 *     (items/index/goTo). Mientras escribes, ninguna cambia (goTo es estable
 *     gracias al useCallback de useInbox) → escribir ya no toca la tira.
 *  2. Ventana: solo se dibujan ~25 botones alrededor del elemento actual
 *     (nadie navega scrolleando 2.000 chips); los extremos "… +N" saltan de
 *     a 25. Menos DOM = página más liviana también al cargar.
 */
const WINDOW_SIZE = 12; // items visibles a cada lado del actual

const InboxStrip = memo(function InboxStrip({
  items,
  index,
  goTo,
}: {
  items: MediaItem[];
  index: number;
  goTo: (i: number) => void;
}) {
  const from = Math.max(0, index - WINDOW_SIZE);
  const to = Math.min(items.length, index + WINDOW_SIZE + 1);
  const visible = items.slice(from, to);

  return (
    <ScrollArea type="auto">
      <Group gap="xs" wrap="nowrap" pb="xs">
        {from > 0 && (
          <Button
            size="xs"
            variant="subtle"
            color="gray"
            style={{ flexShrink: 0 }}
            onClick={() => goTo(Math.max(0, index - WINDOW_SIZE * 2))}
            title="Saltar hacia atrás"
          >
            … +{from}
          </Button>
        )}
        {visible.map((it, i) => {
          const realIndex = from + i;
          return (
            <Button
              key={it.id}
              size="xs"
              variant={realIndex === index ? 'filled' : 'default'}
              color={realIndex === index ? 'blue' : 'gray'}
              onClick={() => goTo(realIndex)}
              style={{ flexShrink: 0, maxWidth: 200 }}
              title={it.name}
            >
              <Text truncate fz="xs">{ICON[it.type]} {it.name}</Text>
            </Button>
          );
        })}
        {to < items.length && (
          <Button
            size="xs"
            variant="subtle"
            color="gray"
            style={{ flexShrink: 0 }}
            onClick={() => goTo(Math.min(items.length - 1, index + WINDOW_SIZE * 2))}
            title="Saltar hacia adelante"
          >
            +{items.length - to} …
          </Button>
        )}
      </Group>
    </ScrollArea>
  );
});
