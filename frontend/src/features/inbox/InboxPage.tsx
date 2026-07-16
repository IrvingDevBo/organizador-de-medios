import {
  Alert, Badge, Button, Card, Center, Grid, Group, Progress, ScrollArea, SegmentedControl, Stack,
  Switch, Text, Title, Tooltip,
} from '@mantine/core';
import { memo, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import type { MediaItem } from '../../types';
import { DescripcionInput } from '../../components/DescripcionInput';
import { MediaPreview } from '../../components/MediaPreview';
import { StarRating } from '../../components/StarRating';
import { mensajeDeError } from '../../lib/apiClient';
import { convertirAVideo } from '../../lib/itemsApi';
import { useDescargaVideo } from '../../lib/useDescargaVideo';
import { useCategorias } from '../categorias/useCategorias';
import * as service from './inboxService';
import { useInbox } from './useInbox';

const ICONO: Record<string, string> = { link: '🔗', video: '🎬', imagen: '🖼️', archivo: '📄' };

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
  const { items, actual, indice, cargando, recargar, quitarActual, saltar, irA } = useInbox();
  const { categorias } = useCategorias();

  const [categoriaId, setCategoriaId] = useState<string | null>(null);
  const [estrellas, setEstrellas] = useState<number | null>(null);
  const [descripcion, setDescripcion] = useState('');
  const [videoAdjunto, setVideoAdjunto] = useState<File | null>(null);
  const [error, setError] = useState('');
  const [ocupado, setOcupado] = useState(false);

  // v1.8 — preferencias de UI (localStorage, no BD: son de interfaz).
  const [rapida, setRapida] = useState(() => localStorage.getItem('clasif_rapida') === '1');
  const [orden, setOrden] = useState<'alfabetico' | 'masusadas'>(
    () => (localStorage.getItem('clasif_orden') as 'alfabetico' | 'masusadas') || 'alfabetico'
  );
  useEffect(() => { localStorage.setItem('clasif_rapida', rapida ? '1' : '0'); }, [rapida]);
  useEffect(() => { localStorage.setItem('clasif_orden', orden); }, [orden]);

  // Orden estable por defecto (alfabético = memoria muscular); "más usadas"
  // usa el conteo que ya trae cada categoría — sin backend nuevo (RF-IC07).
  const categoriasOrdenadas = useMemo(() => {
    const copia = [...categorias];
    copia.sort(orden === 'masusadas'
      ? (a, b) => b.cantidadItems - a.cantidadItems || a.nombre.localeCompare(b.nombre)
      : (a, b) => a.nombre.localeCompare(b.nombre));
    return copia;
  }, [categorias, orden]);

  const esVideo = actual?.tipo === 'video';
  const rapidaActiva = rapida && esVideo; // el modo rápido SOLO aplica a videos (RF-IC05/06)

  // v1.2 — PRD descarga directa: al terminar con éxito, el elemento ya no
  // es un link del inbox → se quita de la cola y se limpia el formulario.
  const descarga = useDescargaVideo(() => {
    quitarActual();
    resetFormulario();
  });

  // URL local del video adjunto: el navegador reproduce el archivo elegido
  // directamente desde disco, sin subirlo todavía (RF-L03).
  const videoUrl = useMemo(
    () => (videoAdjunto ? URL.createObjectURL(videoAdjunto) : null),
    [videoAdjunto]
  );
  useEffect(() => () => { if (videoUrl) URL.revokeObjectURL(videoUrl); }, [videoUrl]);

  // Al cambiar de elemento, el adjunto y el formulario se descartan
  useEffect(() => {
    setVideoAdjunto(null);
    setCategoriaId(null);
    setEstrellas(null);
    setDescripcion('');
    setError('');
  }, [actual?.id]);

  function resetFormulario() {
    setCategoriaId(null);
    setEstrellas(null);
    setDescripcion('');
    setVideoAdjunto(null);
    setError('');
  }

  // v1.8: catIdParam permite clasificar con una categoría explícita (modo
  // rápido: el clic en el botón manda la categoría); sin él usa la seleccionada.
  async function clasificar(catIdParam?: number) {
    if (!actual) return;
    const catId = catIdParam ?? (categoriaId ? Number(categoriaId) : null);
    if (!catId) {
      setError('Elige una categoría (es obligatoria).');
      return;
    }
    setOcupado(true);
    setError('');
    try {
      const desc = descripcion.trim() || null;
      if (actual.tipo === 'link' && videoAdjunto) {
        // PRD link→video: subir + convertir + clasificar en una sola operación
        await convertirAVideo(actual.id, videoAdjunto, catId, estrellas, desc);
      } else {
        await service.clasificar(actual.id, catId, estrellas, desc);
      }
      quitarActual();
      resetFormulario();
    } catch (err) {
      setError(mensajeDeError(err));
      if (String(mensajeDeError(err)).includes('faltante')) await recargar();
    } finally {
      setOcupado(false);
    }
  }

  // v1.8 — clic en un botón de categoría: en modo rápido (video) clasifica al
  // instante (RF-IC05); en modo normal solo la selecciona hasta pulsar Clasificar.
  function onClickCategoria(catId: number) {
    if (rapidaActiva) void clasificar(catId);
    else setCategoriaId(String(catId));
  }

  async function dejarPendiente() {
    if (!actual) return;
    setOcupado(true);
    setError('');
    try {
      await service.marcarPendiente(actual.id);
      quitarActual();
      resetFormulario();
    } catch (err) {
      setError(mensajeDeError(err));
    } finally {
      setOcupado(false);
    }
  }

  async function eliminar() {
    if (!actual) return;
    const msg =
      actual.tipo === 'link'
        ? `¿Eliminar el link "${actual.nombre}"?`
        : `¿Mover "${actual.nombre}" a la carpeta "Para eliminar"?\nPodrás borrarlo definitivamente tú mismo desde Configuración.`;
    if (!window.confirm(msg)) return;
    setOcupado(true);
    setError('');
    try {
      await service.eliminar(actual.id);
      quitarActual();
      resetFormulario();
    } catch (err) {
      setError(mensajeDeError(err));
    } finally {
      setOcupado(false);
    }
  }

  function onElegirVideo(archivo: File | null) {
    setError('');
    setVideoAdjunto(archivo);
  }

  if (cargando) return <Text>Escaneando inbox…</Text>;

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
            <Button onClick={() => void recargar()}>Volver a escanear</Button>
          </Stack>
        </Center>
      </Stack>
    );
  }

  const esLinkConVideo = actual?.tipo === 'link' && videoAdjunto !== null;

  return (
    <Stack>
      <Group>
        <Title order={2}>Inbox</Title>
        <Badge size="lg" variant="light">{indice + 1} de {items.length}</Badge>
        <Button variant="default" size="xs" onClick={() => void recargar()} ml="auto">
          Reescanear
        </Button>
      </Group>

      <Grid align="flex-start">
        <Grid.Col span={{ base: 12, md: 8 }}>
          <Card withBorder padding="md">
            <Stack>
              {esLinkConVideo ? (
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
                      <a href={actual!.url ?? '#'} target="_blank" rel="noopener noreferrer">
                        {actual!.url}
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
                actual && <MediaPreview key={actual.id} item={actual} />
              )}
              {actual && (
                <Text c="dimmed" fz="sm" style={{ wordBreak: 'break-all' }}>
                  {ICONO[actual.tipo]} {esLinkConVideo ? videoAdjunto!.name : actual.nombre}
                </Text>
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
                        esVideo
                          ? 'Con un video: tocar una categoría lo clasifica al instante, sin estrellas ni descripción'
                          : 'Solo se puede activar con un video en pantalla'
                      }
                    >
                      <div style={{ width: 'fit-content' }}>
                        <Switch
                          checked={rapida}
                          onChange={(e) => setRapida(e.currentTarget.checked)}
                          disabled={!esVideo}
                          label="⚡ Clasificación rápida"
                          size="sm"
                        />
                      </div>
                    </Tooltip>
                  </Group>
                  <Group gap="xs" wrap="nowrap">
                    {categorias.length > 1 && (
                      <SegmentedControl
                        size="xs"
                        value={orden}
                        onChange={(v) => setOrden(v as 'alfabetico' | 'masusadas')}
                        data={[
                          { value: 'alfabetico', label: 'A-Z' },
                          { value: 'masusadas', label: 'Más usadas' },
                        ]}
                      />
                    )}
                    {/* v1.9: en modo rápido, Eliminar también vive junto al
                        video — clasificar o descartar sin viajar al panel */}
                    {rapidaActiva && (
                      <Button
                        size="xs"
                        color="red"
                        variant="light"
                        onClick={() => void eliminar()}
                        disabled={ocupado}
                      >
                        🗑 Eliminar
                      </Button>
                    )}
                  </Group>
                </Group>
                {categorias.length === 0 ? (
                  <Text c="dimmed" fz="sm">
                    No tienes categorías aún. <Link to="/categorias">Crea una</Link> primero.
                  </Text>
                ) : (
                  <Group gap="xs">
                    {categoriasOrdenadas.map((c) => (
                      <Button
                        key={c.id}
                        size="sm"
                        variant={categoriaId === String(c.id) ? 'filled' : 'default'}
                        color={categoriaId === String(c.id) ? 'blue' : 'gray'}
                        onClick={() => onClickCategoria(c.id)}
                        disabled={ocupado}
                        title={c.nombre}
                        leftSection={<span style={{ fontSize: 16 }}>{c.icono ?? '📁'}</span>}
                      >
                        {c.nombre}
                      </Button>
                    ))}
                  </Group>
                )}
                {rapidaActiva && (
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
                <StarRating valor={estrellas} onChange={setEstrellas} />
              </div>

              <DescripcionInput value={descripcion} onChange={setDescripcion} />

              {/* v1.2 — PRD descarga directa: progreso/cancelar (RF-D03) */}
              {descarga.activa && descarga.estado?.itemId === actual?.id && (
                <Group gap="sm">
                  <Progress value={descarga.estado!.porcentaje} style={{ flex: 1 }} animated />
                  <Text fz="sm" c="dimmed">{descarga.estado!.mensaje}</Text>
                  <Button size="xs" variant="default" onClick={() => void descarga.cancelar()}>
                    Cancelar
                  </Button>
                </Group>
              )}

              {/* v1.2 — RF-D07: fallo con salidas claras; la clasificación queda en pantalla */}
              {descarga.estado?.fase === 'error' && descarga.estado.itemId === actual?.id && (
                <Alert color="orange" variant="light" withCloseButton onClose={descarga.limpiarError}>
                  <Text fz="sm" fw={600}>{descarga.estado.mensaje}</Text>
                  {descarga.estado.motivo && <Text fz="sm">{descarga.estado.motivo}</Text>}
                  <Text fz="xs" c="dimmed" mt={4}>
                    Puedes reintentar, agregar el video manualmente, o clasificarlo como link.
                  </Text>
                  <Button
                    size="compact-xs"
                    variant="light"
                    mt={6}
                    onClick={() => {
                      descarga.limpiarError();
                      void descarga.iniciar(actual!.id, Number(categoriaId), estrellas, descripcion.trim() || null);
                    }}
                  >
                    🔄 Reintentar
                  </Button>
                </Alert>
              )}
              {descarga.errorInicio && <Alert color="red" variant="light">{descarga.errorInicio}</Alert>}

              {/* v1.1 — RF-L01: agregar/quitar video, solo para links */}
              {actual?.tipo === 'link' && (
                videoAdjunto ? (
                  <Button variant="default" onClick={() => onElegirVideo(null)}>
                    ✖ Quitar video (volver al link)
                  </Button>
                ) : (
                  <Group grow>
                    {/* v1.2 — RF-D01: descarga directa, exige categoría y motor */}
                    <Tooltip
                      label={
                        !descarga.motor?.disponible
                          ? descarga.motor?.mensaje ?? 'Motor de descarga no disponible.'
                          : !categoriaId
                            ? 'Elige una categoría primero'
                            : 'Descargar el video de la URL y guardarlo clasificado'
                      }
                    >
                      <Button
                        variant="light"
                        color="teal"
                        disabled={!categoriaId || !descarga.motor?.disponible || descarga.activa}
                        onClick={() =>
                          void descarga.iniciar(actual!.id, Number(categoriaId), estrellas, descripcion.trim() || null)
                        }
                      >
                        ⬇ Descargar y guardar
                      </Button>
                    </Tooltip>
                    <Button variant="light" component="label" disabled={descarga.activa}>
                      🎬 Agregar video
                      <input
                        type="file"
                        hidden
                        accept="video/mp4,video/webm,video/quicktime,.mp4,.webm,.mov"
                        onChange={(e) => onElegirVideo(e.currentTarget.files?.[0] ?? null)}
                      />
                    </Button>
                  </Group>
                )
              )}

              {/* v1.8: en modo rápido la clasificación se dispara al tocar la
                  categoría, así que el botón grande sería redundante. */}
              {!rapidaActiva && (
                <Button size="md" onClick={() => void clasificar()} loading={ocupado} fullWidth>
                  {esLinkConVideo
                    ? '✔ Convertir en video y clasificar'
                    : `✔ Clasificar${actual?.tipo !== 'link' ? ' y mover' : ''}`}
                </Button>
              )}

              <Group grow>
                <Button variant="default" onClick={saltar} disabled={ocupado}>⏭ Saltar</Button>
                {actual?.tipo === 'link' && (
                  <Button variant="default" onClick={() => void dejarPendiente()} disabled={ocupado}>
                    🕓 Pendiente
                  </Button>
                )}
              </Group>
              {/* v1.9: en modo rápido, Eliminar vive junto al video (arriba);
                  aquí solo en modo normal para no duplicarlo. */}
              {!rapidaActiva && (
                <Button color="red" variant="light" onClick={() => void eliminar()} disabled={ocupado}>
                  🗑 Eliminar
                </Button>
              )}
            </Stack>
          </Card>
        </Grid.Col>
      </Grid>

      <TiraInbox items={items} indice={indice} irA={irA} />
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
 *     (items/indice/irA). Mientras escribes, ninguna cambia (irA es estable
 *     gracias al useCallback de useInbox) → escribir ya no toca la tira.
 *  2. Ventana: solo se dibujan ~25 botones alrededor del elemento actual
 *     (nadie navega scrolleando 2.000 chips); los extremos "… +N" saltan de
 *     a 25. Menos DOM = página más liviana también al cargar.
 */
const TAMANO_VENTANA = 12; // items visibles a cada lado del actual

const TiraInbox = memo(function TiraInbox({
  items,
  indice,
  irA,
}: {
  items: MediaItem[];
  indice: number;
  irA: (i: number) => void;
}) {
  const desde = Math.max(0, indice - TAMANO_VENTANA);
  const hasta = Math.min(items.length, indice + TAMANO_VENTANA + 1);
  const visibles = items.slice(desde, hasta);

  return (
    <ScrollArea type="auto">
      <Group gap="xs" wrap="nowrap" pb="xs">
        {desde > 0 && (
          <Button
            size="xs"
            variant="subtle"
            color="gray"
            style={{ flexShrink: 0 }}
            onClick={() => irA(Math.max(0, indice - TAMANO_VENTANA * 2))}
            title="Saltar hacia atrás"
          >
            … +{desde}
          </Button>
        )}
        {visibles.map((it, i) => {
          const iReal = desde + i;
          return (
            <Button
              key={it.id}
              size="xs"
              variant={iReal === indice ? 'filled' : 'default'}
              color={iReal === indice ? 'blue' : 'gray'}
              onClick={() => irA(iReal)}
              style={{ flexShrink: 0, maxWidth: 200 }}
              title={it.nombre}
            >
              <Text truncate fz="xs">{ICONO[it.tipo]} {it.nombre}</Text>
            </Button>
          );
        })}
        {hasta < items.length && (
          <Button
            size="xs"
            variant="subtle"
            color="gray"
            style={{ flexShrink: 0 }}
            onClick={() => irA(Math.min(items.length - 1, indice + TAMANO_VENTANA * 2))}
            title="Saltar hacia adelante"
          >
            +{items.length - hasta} …
          </Button>
        )}
      </Group>
    </ScrollArea>
  );
});
