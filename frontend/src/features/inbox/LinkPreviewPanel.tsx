import { Alert, Badge, Button, Group, Loader, Stack, Text } from '@mantine/core';
import { useState } from 'react';
import type { LinkAvailability, LinkPreview } from './linkPreviewService';
import { useLinkPreview } from './useLinkPreview';

/**
 * v1.11 — Panel de previsualización de links (PRD sub-fase C).
 *
 * El problema que resuelve: un link no se puede "ver" como un video o una
 * imagen, así que clasificarlo obligaba a abrirlo en el navegador — y a veces
 * a descubrir recién ahí que estaba muerto. Este panel contesta sin abrirlo:
 * de qué trata (miniatura, título, duración, canal) y si sigue vivo (badge).
 *
 * Lo que NO hace, a propósito (NO-objetivos del PRD): no reproduce el video
 * embebido, no guarda nada en la BD, y no descarga la miniatura — el <img>
 * apunta directo al sitio.
 */
export function LinkPreviewPanel({ itemId }: { itemId: number }) {
  const { preview, loading, failed, retry } = useLinkPreview(itemId);

  if (loading) {
    return (
      <Group gap="xs" mih={40}>
        <Loader size="xs" />
        <Text fz="sm" c="dimmed">Consultando el link sin abrirlo… (puede tardar unos segundos)</Text>
      </Group>
    );
  }

  if (failed) {
    return (
      <Alert color="orange" variant="light" p="xs">
        <Group justify="space-between" wrap="nowrap">
          <Text fz="sm">No se pudo previsualizar el link.</Text>
          {/* C10: reintento manual. El backend NO cachea los ❓, así que
              este botón consulta de verdad en vez de devolver el mismo fallo. */}
          <Button size="compact-xs" variant="light" onClick={retry}>🔄 Reintentar</Button>
        </Group>
      </Alert>
    );
  }

  if (!preview) return null;

  return (
    <Group align="flex-start" wrap="nowrap" gap="sm">
      <Thumbnail url={preview.thumbnailUrl} />
      <Stack gap={4} style={{ flex: 1, minWidth: 0 }}>
        <Group gap="xs" wrap="wrap">
          <AvailabilityBadge availability={preview.availability} reason={preview.unavailableReason} />
          {preview.durationSeconds !== null && (
            <Badge variant="default" size="sm">⏱ {formatDuration(preview.durationSeconds)}</Badge>
          )}
        </Group>
        {preview.title && <Text fw={600} lineClamp={2}>{preview.title}</Text>}
        {preview.channel && <Text fz="sm" c="dimmed" lineClamp={1}>📺 {preview.channel}</Text>}
        {!preview.title && preview.availability === 'available' && (
          <Text fz="sm" c="dimmed">El link responde, pero no publica título ni miniatura.</Text>
        )}
        <Group gap="xs">
          <Text fz="xs" c="dimmed">{SOURCE_LABEL[preview.source]}</Text>
          <Button size="compact-xs" variant="subtle" onClick={retry}>🔄 Actualizar</Button>
        </Group>
      </Stack>
    </Group>
  );
}

/**
 * D+3 del PRD: la miniatura es REMOTA. El <img> apunta a la URL del sitio y
 * el navegador la trae; la app no la descarga ni la guarda en el disco del
 * usuario para un dato que caduca solo.
 *
 * onError importa más de lo que parece: si el sitio rompe el enlace de la
 * miniatura (pasa a menudo con contenido viejo), sin esto quedaría el icono
 * de imagen rota. Se usa un <img> nativo y no el Image de Mantine porque
 * necesitamos el fallback controlado por nosotros.
 */
function Thumbnail({ url }: { url: string | null }) {
  const [broken, setBroken] = useState(false);

  if (!url || broken) {
    return (
      <div
        style={{
          width: 160, height: 90, borderRadius: 6, flexShrink: 0,
          background: 'var(--mantine-color-gray-1)',
          display: 'flex', alignItems: 'center', justifyContent: 'center',
        }}
      >
        <Text fz={28}>🔗</Text>
      </div>
    );
  }

  return (
    <img
      src={url}
      alt=""
      referrerPolicy="no-referrer"
      onError={() => setBroken(true)}
      style={{ width: 160, height: 90, objectFit: 'cover', borderRadius: 6, flexShrink: 0 }}
    />
  );
}

/** C4: el badge es el que comunica "no abras esto, ya no está". */
function AvailabilityBadge({
  availability,
  reason,
}: {
  availability: LinkAvailability;
  reason: string | null;
}) {
  const style = BADGE[availability];

  // El motivo solo se agrega si APORTA algo: en login_required la etiqueta ya
  // dice "requiere iniciar sesión", y pegarle "el sitio pide sesión" daba un
  // badge que se repetía a sí mismo. Detectado al verlo en pantalla.
  const detail =
    reason && availability !== 'available' && availability !== 'login_required'
      ? REASON_TEXT[reason] ?? reason
      : null;

  return (
    <Badge color={style.color} variant="light" size="sm">
      {style.label}
      {detail ? `: ${detail}` : ''}
    </Badge>
  );
}

const BADGE: Record<LinkAvailability, { color: string; label: string }> = {
  available: { color: 'teal', label: '✅ Disponible' },
  unavailable: { color: 'red', label: '⛔ No disponible' },
  login_required: { color: 'orange', label: '⛔ Requiere iniciar sesión' },
  unknown: { color: 'gray', label: '❓ No se pudo determinar' },
};

/** Nombres de DownloadErrorType (contrato, inglés) → texto de pantalla (español). */
const REASON_TEXT: Record<string, string> = {
  PrivateOrDeleted: 'privado o eliminado',
  LoginRequired: 'el sitio pide sesión',
  NotAllowed: 'la plataforma no deja leerlo',
  Network: 'falló la conexión',
  NotAVideo: 'no es un video',
  SizeExceeded: 'excede el tamaño permitido',
  Unknown: 'motivo desconocido',
};

const SOURCE_LABEL: Record<LinkPreview['source'], string> = {
  ytdlp: 'Datos del video (yt-dlp)',
  opengraph: 'Datos de la página (Open Graph)',
  none: 'Sin metadatos publicados',
};

/** Segundos → "4:07" o "1:02:33". */
function formatDuration(total: number): string {
  const hours = Math.floor(total / 3600);
  const minutes = Math.floor((total % 3600) / 60);
  const seconds = total % 60;
  const pad = (n: number) => String(n).padStart(2, '0');
  return hours > 0 ? `${hours}:${pad(minutes)}:${pad(seconds)}` : `${minutes}:${pad(seconds)}`;
}
