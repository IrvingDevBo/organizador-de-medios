import {
  Alert, Anchor, Badge, Button, Card, Collapse, FileButton, Group, Progress, Select, Stack, Text,
  Textarea, Title, Tooltip,
} from '@mantine/core';
import { useEffect, useMemo, useState } from 'react';
import type { FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { DescriptionInput } from '../../components/DescriptionInput';
import { StarRating } from '../../components/StarRating';
import { errorMessage } from '../../lib/apiClient';
import { formatShortDate } from '../../lib/formatDate';
import { convertToVideo, getPublishedDate } from '../../lib/itemsApi';
import { useDatesUpdate } from '../../lib/useDatesUpdate';
import { useVideoDownload } from '../../lib/useVideoDownload';
import type { MediaItem } from '../../types';
import { useCategories } from '../categories/useCategories';
import * as service from './linksService';
import type { AddLinksResult } from './linksService';

/**
 * RF-09/RF-10: ingreso de links y cola de pendientes.
 * v1.1: descripción con hashtags + "Agregar video" manual.
 * v1.2:
 *  - PRD duplicados: el resumen del ingreso desglosa omitidos (RF-DUP03)
 *    con lista expandible y salto a la biblioteca (RF-DUP08), y el botón
 *    "Eliminar duplicados" limpia los preexistentes (RF-DUP05/06).
 *  - PRD descarga directa: botón "Descargar y guardar" por link pendiente,
 *    deshabilitado sin categoría (RF-D01), con progreso/cancelar (RF-D03)
 *    y las tres salidas en caso de fallo (RF-D07).
 */

interface LinkForm {
  categoryId: string | null;
  stars: number | null;
  description: string;
}

const EMPTY_FORM: LinkForm = { categoryId: null, stars: null, description: '' };

const REASON_TEXT: Record<string, string> = {
  inbox: 'ya está en tu inbox',
  pending: 'ya está en pendientes',
  classified: 'ya fue clasificado',
  batch: 'repetido en el texto pegado',
};

export function LinksPage() {
  const { categories } = useCategories();
  const [text, setText] = useState('');
  const [result, setResult] = useState<AddLinksResult | null>(null);
  const [resultSource, setResultSource] = useState('');
  const [showSkipped, setShowSkipped] = useState(false);
  const [error, setError] = useState('');
  const [pending, setPending] = useState<MediaItem[]>([]);
  const [forms, setForms] = useState<Record<number, LinkForm>>({});

  // v1.1: video adjunto manual — uno a la vez
  const [attachment, setAttachment] = useState<{ linkId: number; file: File } | null>(null);
  const attachmentUrl = useMemo(
    () => (attachment ? URL.createObjectURL(attachment.file) : null),
    [attachment]
  );
  useEffect(() => () => { if (attachmentUrl) URL.revokeObjectURL(attachmentUrl); }, [attachmentUrl]);

  // v1.2: descarga directa (hook compartido con el inbox)
  const download = useVideoDownload(() => void loadPending());

  // v1.3: lote de fechas de publicación
  const dates = useDatesUpdate(() => void loadPending());
  const [dateLoadingId, setDateLoadingId] = useState<number | null>(null);

  async function fetchDate(link: MediaItem) {
    setError('');
    setDateLoadingId(link.id);
    try {
      const r = await getPublishedDate(link.id);
      if (r.status === 'no_date') setError(`No hay fecha de publicación disponible para ese link.`);
      else if (r.status === 'failed') setError('No se pudo consultar la fecha — reintenta.');
      await loadPending();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setDateLoadingId(null);
    }
  }

  async function loadPending() {
    setPending(await service.listPending());
  }

  useEffect(() => {
    void loadPending();
  }, []);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    setResult(null);
    try {
      const r = await service.addLinks(text);
      setResult(r);
      setResultSource('');
      setShowSkipped(false);
      setText('');
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function onFile(file: File | null) {
    if (!file) return;
    setError('');
    setResult(null);
    try {
      const content = await file.text();
      const r = await service.addLinks(content);
      setResult(r);
      setResultSource(` del archivo "${file.name}"`);
      setShowSkipped(false);
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  /** v1.2 — RF-DUP05/06: confirmación con conteo previo y resumen posterior. */
  async function cleanDuplicates() {
    setError('');
    try {
      const preview = await service.countDuplicates();
      if (preview.toRemove === 0) {
        window.alert('No se encontraron links duplicados. 👍');
        return;
      }
      if (!window.confirm(
        `Se encontraron ${preview.toRemove} link(s) duplicado(s) en ${preview.groups} grupo(s).\n` +
        'Se conservará el más antiguo de cada grupo (trasladando descripción/estrellas si hiciera falta). ¿Eliminarlos?'
      )) return;

      const r = await service.removeDuplicates();
      window.alert(
        `Limpieza completada: ${r.removed} duplicado(s) eliminado(s)` +
        (r.dataMoved > 0 ? `, datos trasladados en ${r.dataMoved} caso(s).` : '.')
      );
      await loadPending();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  function setForm(id: number, changes: Partial<LinkForm>) {
    setForms((prev) => ({ ...prev, [id]: { ...(prev[id] ?? EMPTY_FORM), ...changes } }));
  }

  async function classify(link: MediaItem) {
    const form = forms[link.id] ?? EMPTY_FORM;
    if (!form.categoryId) {
      setError(`Elige una categoría para "${link.name}".`);
      return;
    }
    setError('');
    try {
      const desc = form.description.trim() || null;
      if (attachment?.linkId === link.id) {
        await convertToVideo(link.id, attachment.file, Number(form.categoryId), form.stars, desc);
        setAttachment(null);
      } else {
        await service.classify(link.id, Number(form.categoryId), form.stars, desc);
      }
      await loadPending();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  async function remove(link: MediaItem) {
    if (!window.confirm(`¿Eliminar el link "${link.name}"?`)) return;
    try {
      await service.remove(link.id);
      if (attachment?.linkId === link.id) setAttachment(null);
      await loadPending();
    } catch (err) {
      setError(errorMessage(err));
    }
  }

  const categoryOptions = categories.map((c) => ({ value: String(c.id), label: c.name }));

  return (
    <Stack>
      <Title order={2}>Links</Title>

      <Card withBorder padding="lg">
        <Stack>
          <div>
            <Title order={4}>Agregar links</Title>
            <Text c="dimmed" fz="sm">
              Pega una o varias URLs (o el texto completo de un chat) — o importa el export .txt de
              WhatsApp. Los links extraídos entran al inbox; los duplicados se descartan solos.
            </Text>
          </div>

          {/* v1.2 — RF-DUP03: resumen con desglose + lista expandible */}
          {result && (
            <Alert color={result.added > 0 ? 'green' : 'yellow'} variant="light">
              <Text fz="sm">
                Se agregaron <b>{result.added}</b> link(s){resultSource}.
                {result.duplicates > 0 && (
                  <>
                    {' '}Se omitieron <b>{result.duplicates}</b> duplicado(s)
                    {' '}({result.skippedUnclassified} sin clasificar, {result.skippedClassified} ya clasificados).
                  </>
                )}
              </Text>
              {result.skipped.length > 0 && (
                <>
                  <Button size="compact-xs" variant="subtle" mt={4} onClick={() => setShowSkipped(!showSkipped)}>
                    {showSkipped ? 'Ocultar omitidos ▴' : 'Ver omitidos ▾'}
                  </Button>
                  <Collapse in={showSkipped}>
                    <Stack gap={4} mt="xs">
                      {result.skipped.map((o, i) => (
                        <Group key={i} gap="xs" wrap="nowrap">
                          <Badge size="xs" variant="light" color={o.reason === 'classified' ? 'grape' : 'gray'}>
                            {REASON_TEXT[o.reason]}
                          </Badge>
                          <Text fz="xs" style={{ wordBreak: 'break-all', flex: 1 }}>{o.url}</Text>
                          {o.reason === 'classified' && (
                            <Anchor component={Link} to={`/library?q=${encodeURIComponent(o.url)}`} fz="xs">
                              ver en biblioteca →
                            </Anchor>
                          )}
                        </Group>
                      ))}
                    </Stack>
                  </Collapse>
                </>
              )}
            </Alert>
          )}
          {error && <Alert color="red" variant="light">{error}</Alert>}

          <form onSubmit={onSubmit}>
            <Stack>
              <Textarea
                rows={5}
                autosize
                minRows={4}
                placeholder={'https://youtube.com/watch?v=...\nhttps://instagram.com/p/...'}
                value={text}
                onChange={(e) => setText(e.currentTarget.value)}
              />
              <Group>
                <Button type="submit" disabled={!text.trim()}>Extraer y agregar</Button>
                <FileButton onChange={onFile} accept="text/plain">
                  {(props) => <Button variant="default" {...props}>📄 Importar export .txt de WhatsApp</Button>}
                </FileButton>
                {/* v1.2 — RF-DUP05: limpieza bajo demanda (decisión: nunca automática) */}
                <Button variant="default" ml="auto" onClick={() => void cleanDuplicates()}>
                  🧹 Eliminar duplicados
                </Button>
                {/* v1.3 — RF-FP05: lote de fechas de publicación */}
                {dates.active ? (
                  <Button variant="default" color="orange" onClick={() => void dates.cancel()}>
                    Cancelar dates
                  </Button>
                ) : (
                  <Button variant="default" onClick={() => void dates.start()}>
                    📅 Actualizar fechas
                  </Button>
                )}
              </Group>

              {/* v1.3 — progreso / resumen del lote de fechas */}
              {dates.error && <Alert color="red" variant="light">{dates.error}</Alert>}
              {dates.status && (
                <Alert
                  color={dates.status.phase === 'completed' ? 'green' : dates.status.phase === 'cancelled' ? 'yellow' : 'blue'}
                  variant="light"
                  withCloseButton={dates.status.phase !== 'processing'}
                  onClose={dates.dismiss}
                >
                  {dates.status.phase === 'processing' ? (
                    <>
                      <Group justify="space-between" mb={4}>
                        <Text fz="sm">{dates.status.message}</Text>
                        <Text fz="sm" c="dimmed">
                          ✓{dates.status.withDate} · sin fecha {dates.status.withoutDate} · fallidos {dates.status.failed}
                        </Text>
                      </Group>
                      <Progress
                        value={dates.status.total > 0 ? (dates.status.processed / dates.status.total) * 100 : 0}
                        animated
                      />
                    </>
                  ) : (
                    <Text fz="sm">{dates.status.message}</Text>
                  )}
                </Alert>
              )}
            </Stack>
          </form>
        </Stack>
      </Card>

      <Card withBorder padding="lg">
        <Stack>
          <Title order={4}>Cola de pendientes ({pending.length})</Title>
          {download.startError && <Alert color="red" variant="light">{download.startError}</Alert>}
          {pending.length === 0 ? (
            <Text c="dimmed">
              No hay links pendientes. Los links del inbox que marques como "Pendiente" aparecerán aquí.
            </Text>
          ) : (
            <Stack gap="lg">
              {pending.map((link) => {
                const form = forms[link.id] ?? EMPTY_FORM;
                const thisAttachment = attachment?.linkId === link.id ? attachment : null;
                const isDownloading = download.active && download.status?.itemId === link.id;
                const downloadError =
                  download.status?.phase === 'error' && download.status.itemId === link.id
                    ? download.status
                    : null;
                return (
                  <Stack
                    key={link.id}
                    gap="xs"
                    style={{ borderTop: '1px solid var(--mantine-color-dark-4)', paddingTop: 12 }}
                  >
                    <Anchor href={link.url ?? '#'} target="_blank" rel="noopener noreferrer" style={{ wordBreak: 'break-all' }}>
                      {link.url}
                    </Anchor>

                    {/* v1.3 — RF-FP04/FP08: fecha de publicación por link */}
                    <Group gap="xs">
                      {link.publishedAt ? (
                        <Text fz="xs" c="dimmed">📅 publicado {formatShortDate(link.publishedAt)}</Text>
                      ) : (
                        <Button
                          size="compact-xs"
                          variant="subtle"
                          loading={dateLoadingId === link.id}
                          onClick={() => void fetchDate(link)}
                        >
                          📅 Obtener fecha
                        </Button>
                      )}
                    </Group>

                    {thisAttachment && (
                      <>
                        <video
                          src={attachmentUrl!}
                          controls
                          style={{ width: '100%', maxHeight: 320, borderRadius: 8, background: '#000' }}
                        />
                        <Text fz="xs" c="dimmed">
                          🎬 {thisAttachment.file.name} — al classify, este link se convertirá en
                          video y el archivo se guardará en la carpeta de la categoría.
                        </Text>
                      </>
                    )}

                    {/* v1.2 — RF-D03: progreso y cancelación */}
                    {isDownloading && (
                      <Group gap="sm">
                        <Progress value={download.status!.percent} style={{ flex: 1 }} animated />
                        <Text fz="sm" c="dimmed">{download.status!.message}</Text>
                        <Button size="xs" variant="default" onClick={() => void download.cancel()}>
                          Cancelar
                        </Button>
                      </Group>
                    )}

                    {/* v1.2 — RF-D07: fallo con salidas claras (la clasificación sigue en pantalla) */}
                    {downloadError && (
                      <Alert color="orange" variant="light" withCloseButton onClose={download.clearError}>
                        <Text fz="sm" fw={600}>{downloadError.message}</Text>
                        {downloadError.reason && <Text fz="sm">{downloadError.reason}</Text>}
                        <Text fz="xs" c="dimmed" mt={4}>
                          Puedes reintentar, agregar el video manualmente, o clasificarlo como link con
                          los datos ya ingresados.
                        </Text>
                        <Button
                          size="compact-xs"
                          variant="light"
                          mt={6}
                          onClick={() => {
                            download.clearError();
                            void download.start(
                              link.id, Number(form.categoryId), form.stars, form.description.trim() || null);
                          }}
                        >
                          🔄 Reintentar
                        </Button>
                      </Alert>
                    )}

                    <DescriptionInput
                      value={form.description}
                      onChange={(v) => setForm(link.id, { description: v })}
                      minRows={2}
                    />

                    <Group>
                      <Select
                        placeholder="— Categoría —"
                        data={categoryOptions}
                        value={form.categoryId}
                        onChange={(v) => setForm(link.id, { categoryId: v })}
                        w={180}
                      />
                      <StarRating value={form.stars} onChange={(v) => setForm(link.id, { stars: v })} />

                      {/* v1.2 — RF-D01: deshabilitado sin categoría / sin motor */}
                      <Tooltip
                        label={
                          !download.engine?.available
                            ? download.engine?.message ?? 'Motor de descarga no disponible.'
                            : !form.categoryId
                              ? 'Elige una categoría primero'
                              : 'Descargar el video de la URL y guardarlo clasificado'
                        }
                      >
                        <Button
                          variant="light"
                          color="teal"
                          disabled={!form.categoryId || !download.engine?.available || download.active || !!thisAttachment}
                          onClick={() =>
                            void download.start(
                              link.id, Number(form.categoryId), form.stars, form.description.trim() || null)
                          }
                        >
                          ⬇ Descargar y guardar
                        </Button>
                      </Tooltip>

                      {thisAttachment ? (
                        <Button variant="default" onClick={() => setAttachment(null)}>
                          ✖ Quitar video
                        </Button>
                      ) : (
                        <Button variant="light" component="label" disabled={download.active}>
                          🎬 Agregar video
                          <input
                            type="file"
                            hidden
                            accept="video/mp4,video/webm,video/quicktime,.mp4,.webm,.mov"
                            onChange={(e) => {
                              const f = e.currentTarget.files?.[0];
                              if (f) setAttachment({ linkId: link.id, file: f });
                            }}
                          />
                        </Button>
                      )}

                      <Button onClick={() => void classify(link)} disabled={download.active}>
                        {thisAttachment ? 'Convertir y clasificar' : 'Clasificar'}
                      </Button>
                      <Button color="red" variant="light" onClick={() => void remove(link)} disabled={download.active}>
                        Eliminar
                      </Button>
                    </Group>
                  </Stack>
                );
              })}
            </Stack>
          )}
        </Stack>
      </Card>
    </Stack>
  );
}
