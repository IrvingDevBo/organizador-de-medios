import { Button, Group, Text } from '@mantine/core';
import { formatShortDate } from '../../lib/formatDate';
import type { MediaItem } from '../../types';

/**
 * v1.11 — Cabecera del item, encima del visor (PRD sub-fases A y B).
 *
 * POR QUÉ existe este componente: el PRD lo pide explícitamente — "definir en
 * el frontend un componente único de cabecera del item para no duplicar
 * layout por tipo". Antes de v1.11, Eliminar estaba dos veces en InboxPage
 * (una en el panel derecho, otra junto al video solo en modo rápido) y había
 * que acordarse de tocar las dos. Ahora hay UNA barra, igual para video,
 * imagen y link (A1), y también en modo rápido (A4).
 *
 * A3 — LAYOUT ESTABLE: la barra se renderiza SIEMPRE y con altura fija
 * (mih), en los tres tipos y en los dos modos. Si el botón apareciera y
 * desapareciera según el estado, el video saltaría hacia arriba y hacia abajo
 * justo cuando el usuario va a hacer clic — el clásico desplazamiento que
 * hace fallar el clic. Que la altura no dependa del contenido es el arreglo.
 */
export function ItemHeaderBar({
  item,
  onRemove,
  disabled,
}: {
  item: MediaItem;
  onRemove: () => void;
  disabled: boolean;
}) {
  return (
    <Group justify="space-between" wrap="nowrap" mih={36} gap="xs">
      {/* B1/B2: la fecha solo tiene sentido en links (los archivos del disco
          no tienen "fecha de publicación"). El div vacío conserva la
          distribución cuando no hay nada que decir. */}
      <div style={{ minWidth: 0 }}>
        {item.type === 'link' && <PublishedDate item={item} />}
      </div>

      {/* A2: el comportamiento no cambió, solo el lugar — sigue moviendo el
          archivo a "_Para eliminar" (el confirm y la llamada viven en la
          página, como antes). */}
      <Button
        size="xs"
        color="red"
        variant="light"
        onClick={onRemove}
        disabled={disabled}
        style={{ flexShrink: 0 }}
      >
        🗑 Eliminar
      </Button>
    </Group>
  );
}

/**
 * v1.11 (B1–B3) — La fecha ya se obtenía y guardaba desde v1.3; aquí solo se
 * muestra en un lugar nuevo. El backend no cambió: `publishedAt` ya viajaba
 * en el DTO del item.
 *
 * Los tres estados posibles NO son dos (B2): "hay fecha", "se consultó y no
 * había" y "todavía no se consultó" son cosas distintas, y confundir las dos
 * últimas le haría creer al usuario que el link no tiene fecha cuando en
 * realidad nadie preguntó todavía. Por eso el tercer caso no muestra nada.
 */
function PublishedDate({ item }: { item: MediaItem }) {
  if (item.publishedAt) {
    // B3: mismo formato que la biblioteca y la cola de links (formatShortDate).
    return <Text fz="sm" c="dimmed">📅 Publicado: {formatShortDate(item.publishedAt)}</Text>;
  }

  if (item.publishedAtChecked) {
    return <Text fz="sm" c="dimmed">📅 Fecha no disponible</Text>;
  }

  return null; // aún no se consultó: no hay nada honesto que decir
}
