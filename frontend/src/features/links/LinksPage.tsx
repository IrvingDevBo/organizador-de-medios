import {
  Alert, Anchor, Badge, Button, Card, Collapse, FileButton, Group, Progress, Select, Stack, Text,
  Textarea, Title, Tooltip,
} from '@mantine/core';
import { useEffect, useMemo, useState } from 'react';
import type { FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { DescripcionInput } from '../../components/DescripcionInput';
import { StarRating } from '../../components/StarRating';
import { mensajeDeError } from '../../lib/apiClient';
import { formatFechaCorta } from '../../lib/formatFecha';
import { convertirAVideo, obtenerFechaPublicacion } from '../../lib/itemsApi';
import { useActualizacionFechas } from '../../lib/useActualizacionFechas';
import { useDescargaVideo } from '../../lib/useDescargaVideo';
import type { MediaItem } from '../../types';
import { useCategorias } from '../categorias/useCategorias';
import * as service from './linksService';
import type { ResultadoIngreso } from './linksService';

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

interface FormLink {
  categoriaId: string | null;
  estrellas: number | null;
  descripcion: string;
}

const FORM_VACIO: FormLink = { categoriaId: null, estrellas: null, descripcion: '' };

const MOTIVO_TEXTO: Record<string, string> = {
  inbox: 'ya está en tu inbox',
  pendiente: 'ya está en pendientes',
  clasificado: 'ya fue clasificado',
  lote: 'repetido en el texto pegado',
};

export function LinksPage() {
  const { categorias } = useCategorias();
  const [texto, setTexto] = useState('');
  const [resultado, setResultado] = useState<ResultadoIngreso | null>(null);
  const [origenResultado, setOrigenResultado] = useState('');
  const [verOmitidos, setVerOmitidos] = useState(false);
  const [error, setError] = useState('');
  const [pendientes, setPendientes] = useState<MediaItem[]>([]);
  const [clasificando, setClasificando] = useState<Record<number, FormLink>>({});

  // v1.1: video adjunto manual — uno a la vez
  const [adjunto, setAdjunto] = useState<{ linkId: number; archivo: File } | null>(null);
  const adjuntoUrl = useMemo(
    () => (adjunto ? URL.createObjectURL(adjunto.archivo) : null),
    [adjunto]
  );
  useEffect(() => () => { if (adjuntoUrl) URL.revokeObjectURL(adjuntoUrl); }, [adjuntoUrl]);

  // v1.2: descarga directa (hook compartido con el inbox)
  const descarga = useDescargaVideo(() => void cargarPendientes());

  // v1.3: lote de fechas de publicación
  const fechas = useActualizacionFechas(() => void cargarPendientes());
  const [fechaCargandoId, setFechaCargandoId] = useState<number | null>(null);

  async function obtenerFecha(link: MediaItem) {
    setError('');
    setFechaCargandoId(link.id);
    try {
      const r = await obtenerFechaPublicacion(link.id);
      if (r.estado === 'sin_fecha') setError(`No hay fecha de publicación disponible para ese link.`);
      else if (r.estado === 'fallo') setError('No se pudo consultar la fecha — reintenta.');
      await cargarPendientes();
    } catch (err) {
      setError(mensajeDeError(err));
    } finally {
      setFechaCargandoId(null);
    }
  }

  async function cargarPendientes() {
    setPendientes(await service.listarPendientes());
  }

  useEffect(() => {
    void cargarPendientes();
  }, []);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError('');
    setResultado(null);
    try {
      const r = await service.ingresar(texto);
      setResultado(r);
      setOrigenResultado('');
      setVerOmitidos(false);
      setTexto('');
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function onArchivo(archivo: File | null) {
    if (!archivo) return;
    setError('');
    setResultado(null);
    try {
      const contenido = await archivo.text();
      const r = await service.ingresar(contenido);
      setResultado(r);
      setOrigenResultado(` del archivo "${archivo.name}"`);
      setVerOmitidos(false);
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  /** v1.2 — RF-DUP05/06: confirmación con conteo previo y resumen posterior. */
  async function limpiarDuplicados() {
    setError('');
    try {
      const preview = await service.contarDuplicados();
      if (preview.aEliminar === 0) {
        window.alert('No se encontraron links duplicados. 👍');
        return;
      }
      if (!window.confirm(
        `Se encontraron ${preview.aEliminar} link(s) duplicado(s) en ${preview.grupos} grupo(s).\n` +
        'Se conservará el más antiguo de cada grupo (trasladando descripción/estrellas si hiciera falta). ¿Eliminarlos?'
      )) return;

      const r = await service.eliminarDuplicados();
      window.alert(
        `Limpieza completada: ${r.eliminados} duplicado(s) eliminado(s)` +
        (r.datosTrasladados > 0 ? `, datos trasladados en ${r.datosTrasladados} caso(s).` : '.')
      );
      await cargarPendientes();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  function setForm(id: number, cambios: Partial<FormLink>) {
    setClasificando((prev) => ({ ...prev, [id]: { ...(prev[id] ?? FORM_VACIO), ...cambios } }));
  }

  async function clasificar(link: MediaItem) {
    const form = clasificando[link.id] ?? FORM_VACIO;
    if (!form.categoriaId) {
      setError(`Elige una categoría para "${link.nombre}".`);
      return;
    }
    setError('');
    try {
      const desc = form.descripcion.trim() || null;
      if (adjunto?.linkId === link.id) {
        await convertirAVideo(link.id, adjunto.archivo, Number(form.categoriaId), form.estrellas, desc);
        setAdjunto(null);
      } else {
        await service.clasificar(link.id, Number(form.categoriaId), form.estrellas, desc);
      }
      await cargarPendientes();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  async function eliminar(link: MediaItem) {
    if (!window.confirm(`¿Eliminar el link "${link.nombre}"?`)) return;
    try {
      await service.eliminar(link.id);
      if (adjunto?.linkId === link.id) setAdjunto(null);
      await cargarPendientes();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  }

  const opcionesCategoria = categorias.map((c) => ({ value: String(c.id), label: c.nombre }));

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
          {resultado && (
            <Alert color={resultado.agregados > 0 ? 'green' : 'yellow'} variant="light">
              <Text fz="sm">
                Se agregaron <b>{resultado.agregados}</b> link(s){origenResultado}.
                {resultado.duplicados > 0 && (
                  <>
                    {' '}Se omitieron <b>{resultado.duplicados}</b> duplicado(s)
                    {' '}({resultado.omitidosSinClasificar} sin clasificar, {resultado.omitidosClasificados} ya clasificados).
                  </>
                )}
              </Text>
              {resultado.omitidos.length > 0 && (
                <>
                  <Button size="compact-xs" variant="subtle" mt={4} onClick={() => setVerOmitidos(!verOmitidos)}>
                    {verOmitidos ? 'Ocultar omitidos ▴' : 'Ver omitidos ▾'}
                  </Button>
                  <Collapse in={verOmitidos}>
                    <Stack gap={4} mt="xs">
                      {resultado.omitidos.map((o, i) => (
                        <Group key={i} gap="xs" wrap="nowrap">
                          <Badge size="xs" variant="light" color={o.motivo === 'clasificado' ? 'grape' : 'gray'}>
                            {MOTIVO_TEXTO[o.motivo]}
                          </Badge>
                          <Text fz="xs" style={{ wordBreak: 'break-all', flex: 1 }}>{o.url}</Text>
                          {o.motivo === 'clasificado' && (
                            <Anchor component={Link} to={`/biblioteca?q=${encodeURIComponent(o.url)}`} fz="xs">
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
                value={texto}
                onChange={(e) => setTexto(e.currentTarget.value)}
              />
              <Group>
                <Button type="submit" disabled={!texto.trim()}>Extraer y agregar</Button>
                <FileButton onChange={onArchivo} accept="text/plain">
                  {(props) => <Button variant="default" {...props}>📄 Importar export .txt de WhatsApp</Button>}
                </FileButton>
                {/* v1.2 — RF-DUP05: limpieza bajo demanda (decisión: nunca automática) */}
                <Button variant="default" ml="auto" onClick={() => void limpiarDuplicados()}>
                  🧹 Eliminar duplicados
                </Button>
                {/* v1.3 — RF-FP05: lote de fechas de publicación */}
                {fechas.activo ? (
                  <Button variant="default" color="orange" onClick={() => void fechas.cancelar()}>
                    Cancelar fechas
                  </Button>
                ) : (
                  <Button variant="default" onClick={() => void fechas.iniciar()}>
                    📅 Actualizar fechas
                  </Button>
                )}
              </Group>

              {/* v1.3 — progreso / resumen del lote de fechas */}
              {fechas.error && <Alert color="red" variant="light">{fechas.error}</Alert>}
              {fechas.estado && (
                <Alert
                  color={fechas.estado.fase === 'completado' ? 'green' : fechas.estado.fase === 'cancelado' ? 'yellow' : 'blue'}
                  variant="light"
                  withCloseButton={fechas.estado.fase !== 'procesando'}
                  onClose={fechas.descartar}
                >
                  {fechas.estado.fase === 'procesando' ? (
                    <>
                      <Group justify="space-between" mb={4}>
                        <Text fz="sm">{fechas.estado.mensaje}</Text>
                        <Text fz="sm" c="dimmed">
                          ✓{fechas.estado.conFecha} · sin fecha {fechas.estado.sinFecha} · fallidos {fechas.estado.fallidos}
                        </Text>
                      </Group>
                      <Progress
                        value={fechas.estado.total > 0 ? (fechas.estado.procesados / fechas.estado.total) * 100 : 0}
                        animated
                      />
                    </>
                  ) : (
                    <Text fz="sm">{fechas.estado.mensaje}</Text>
                  )}
                </Alert>
              )}
            </Stack>
          </form>
        </Stack>
      </Card>

      <Card withBorder padding="lg">
        <Stack>
          <Title order={4}>Cola de pendientes ({pendientes.length})</Title>
          {descarga.errorInicio && <Alert color="red" variant="light">{descarga.errorInicio}</Alert>}
          {pendientes.length === 0 ? (
            <Text c="dimmed">
              No hay links pendientes. Los links del inbox que marques como "Pendiente" aparecerán aquí.
            </Text>
          ) : (
            <Stack gap="lg">
              {pendientes.map((link) => {
                const form = clasificando[link.id] ?? FORM_VACIO;
                const esteAdjunto = adjunto?.linkId === link.id ? adjunto : null;
                const estaDescargando = descarga.activa && descarga.estado?.itemId === link.id;
                const errorDescarga =
                  descarga.estado?.fase === 'error' && descarga.estado.itemId === link.id
                    ? descarga.estado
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
                      {link.fechaPublicacion ? (
                        <Text fz="xs" c="dimmed">📅 publicado {formatFechaCorta(link.fechaPublicacion)}</Text>
                      ) : (
                        <Button
                          size="compact-xs"
                          variant="subtle"
                          loading={fechaCargandoId === link.id}
                          onClick={() => void obtenerFecha(link)}
                        >
                          📅 Obtener fecha
                        </Button>
                      )}
                    </Group>

                    {esteAdjunto && (
                      <>
                        <video
                          src={adjuntoUrl!}
                          controls
                          style={{ width: '100%', maxHeight: 320, borderRadius: 8, background: '#000' }}
                        />
                        <Text fz="xs" c="dimmed">
                          🎬 {esteAdjunto.archivo.name} — al clasificar, este link se convertirá en
                          video y el archivo se guardará en la carpeta de la categoría.
                        </Text>
                      </>
                    )}

                    {/* v1.2 — RF-D03: progreso y cancelación */}
                    {estaDescargando && (
                      <Group gap="sm">
                        <Progress value={descarga.estado!.porcentaje} style={{ flex: 1 }} animated />
                        <Text fz="sm" c="dimmed">{descarga.estado!.mensaje}</Text>
                        <Button size="xs" variant="default" onClick={() => void descarga.cancelar()}>
                          Cancelar
                        </Button>
                      </Group>
                    )}

                    {/* v1.2 — RF-D07: fallo con salidas claras (la clasificación sigue en pantalla) */}
                    {errorDescarga && (
                      <Alert color="orange" variant="light" withCloseButton onClose={descarga.limpiarError}>
                        <Text fz="sm" fw={600}>{errorDescarga.mensaje}</Text>
                        {errorDescarga.motivo && <Text fz="sm">{errorDescarga.motivo}</Text>}
                        <Text fz="xs" c="dimmed" mt={4}>
                          Puedes reintentar, agregar el video manualmente, o clasificarlo como link con
                          los datos ya ingresados.
                        </Text>
                        <Button
                          size="compact-xs"
                          variant="light"
                          mt={6}
                          onClick={() => {
                            descarga.limpiarError();
                            void descarga.iniciar(
                              link.id, Number(form.categoriaId), form.estrellas, form.descripcion.trim() || null);
                          }}
                        >
                          🔄 Reintentar
                        </Button>
                      </Alert>
                    )}

                    <DescripcionInput
                      value={form.descripcion}
                      onChange={(v) => setForm(link.id, { descripcion: v })}
                      minRows={2}
                    />

                    <Group>
                      <Select
                        placeholder="— Categoría —"
                        data={opcionesCategoria}
                        value={form.categoriaId}
                        onChange={(v) => setForm(link.id, { categoriaId: v })}
                        w={180}
                      />
                      <StarRating valor={form.estrellas} onChange={(v) => setForm(link.id, { estrellas: v })} />

                      {/* v1.2 — RF-D01: deshabilitado sin categoría / sin motor */}
                      <Tooltip
                        label={
                          !descarga.motor?.disponible
                            ? descarga.motor?.mensaje ?? 'Motor de descarga no disponible.'
                            : !form.categoriaId
                              ? 'Elige una categoría primero'
                              : 'Descargar el video de la URL y guardarlo clasificado'
                        }
                      >
                        <Button
                          variant="light"
                          color="teal"
                          disabled={!form.categoriaId || !descarga.motor?.disponible || descarga.activa || !!esteAdjunto}
                          onClick={() =>
                            void descarga.iniciar(
                              link.id, Number(form.categoriaId), form.estrellas, form.descripcion.trim() || null)
                          }
                        >
                          ⬇ Descargar y guardar
                        </Button>
                      </Tooltip>

                      {esteAdjunto ? (
                        <Button variant="default" onClick={() => setAdjunto(null)}>
                          ✖ Quitar video
                        </Button>
                      ) : (
                        <Button variant="light" component="label" disabled={descarga.activa}>
                          🎬 Agregar video
                          <input
                            type="file"
                            hidden
                            accept="video/mp4,video/webm,video/quicktime,.mp4,.webm,.mov"
                            onChange={(e) => {
                              const f = e.currentTarget.files?.[0];
                              if (f) setAdjunto({ linkId: link.id, archivo: f });
                            }}
                          />
                        </Button>
                      )}

                      <Button onClick={() => void clasificar(link)} disabled={descarga.activa}>
                        {esteAdjunto ? 'Convertir y clasificar' : 'Clasificar'}
                      </Button>
                      <Button color="red" variant="light" onClick={() => void eliminar(link)} disabled={descarga.activa}>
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
