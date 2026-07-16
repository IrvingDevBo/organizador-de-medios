import { Button, Center, Image, Stack, Text } from '@mantine/core';
import { useState } from 'react';
import { mediaUrl } from '../lib/apiClient';
import type { MediaItem } from '../types';

/**
 * Previsualizador según el tipo de contenido (PRD sección 5):
 *  - video → player HTML5 nativo (el backend soporta range requests, por eso
 *    se puede saltar a cualquier punto del video).
 *  - imagen → componente Image de Mantine, con zoom al hacer clic.
 *  - link → tarjeta con la URL y botón para abrirla en el navegador.
 *  - archivo no soportado → aviso "no previsualizable" (PRD 8.4).
 */
export function MediaPreview({ item }: { item: MediaItem }) {
  const [zoom, setZoom] = useState(false);

  if (item.estado === 'faltante') {
    return (
      <Center h={300}>
        <Stack align="center" gap="xs">
          <Text fz={48}>⚠️</Text>
          <Text c="dimmed">Este archivo ya no existe en el disco (faltante).</Text>
        </Stack>
      </Center>
    );
  }

  switch (item.tipo) {
    case 'video':
      return (
        <video
          src={mediaUrl(item.id)}
          controls
          autoPlay
          style={{ width: '100%', maxHeight: '60vh', borderRadius: 8, background: '#000' }}
        >
          Tu navegador no puede reproducir este video.
        </video>
      );

    case 'imagen':
      return (
        <Image
          src={mediaUrl(item.id)}
          alt={item.nombre}
          fit={zoom ? 'cover' : 'contain'}
          mah={zoom ? undefined : '60vh'}
          onClick={() => setZoom(!zoom)}
          style={{ cursor: zoom ? 'zoom-out' : 'zoom-in' }}
          title={zoom ? 'Clic para alejar' : 'Clic para acercar'}
        />
      );

    case 'link':
      return (
        <Center mih={280}>
          <Stack align="center" gap="md" maw={520}>
            <Text fz={48}>🔗</Text>
            <Text ta="center" style={{ wordBreak: 'break-all' }}>{item.url}</Text>
            <Button component="a" href={item.url ?? '#'} target="_blank" rel="noopener noreferrer">
              Abrir link en el navegador
            </Button>
          </Stack>
        </Center>
      );

    default:
      return (
        <Center mih={280}>
          <Stack align="center" gap="xs">
            <Text fz={48}>📄</Text>
            <Text fw={600}>{item.nombre}</Text>
            <Text c="dimmed" ta="center">
              Formato {item.extension ?? 'desconocido'} no previsualizable. Igual puedes clasificarlo o
              eliminarlo.
            </Text>
          </Stack>
        </Center>
      );
  }
}
