import { Button, Popover, ScrollArea, SimpleGrid, Text } from '@mantine/core';
import { useState } from 'react';

/**
 * v1.8 — Selector de emoji para las categorías (PRD categorías-iconos).
 * CONCEPTO: componente controlado y SIN dependencias.
 * QUÉ: un botón que muestra el emoji actual y abre un Popover con una paleta
 * curada; no usa ninguna librería de emoji picker (política del proyecto de
 * mantener dependencias al mínimo). La paleta cubre los temas típicos de
 * categorías (comida, trabajo, hogar, ejercicio, estudio, ocio, compras…).
 */

const PALETA = [
  '🍳', '🍕', '🍔', '🥗', '🍰', '☕', '🍷', '🥑',
  '💼', '📊', '💻', '📈', '📝', '📅', '📎', '🗂️',
  '🏠', '🧹', '🛋️', '🔧', '🪴', '🧺', '🛏️', '🚿',
  '🏋️', '🏃', '⚽', '🧘', '💪', '🚴', '🥊', '⛰️',
  '📚', '🎓', '✏️', '🧠', '🔬', '🌐', '🗣️', '💡',
  '🎬', '🎵', '🎮', '📷', '🎨', '🎧', '📺', '🎤',
  '🛒', '👗', '👟', '💄', '🛍️', '⌚', '💍', '🕶️',
  '✈️', '🏖️', '🗺️', '🚗', '📍', '🏝️', '🎒', '🧳',
  '❤️', '⭐', '🔥', '📌', '🏷️', '🎉', '🎁', '💰',
  '🐶', '🌱', '🧾', '🩺', '⚙️', '🔒', '📦', '🌟',
];

interface Props {
  value: string | null;
  onChange: (emoji: string | null) => void;
}

export function EmojiPicker({ value, onChange }: Props) {
  const [abierto, setAbierto] = useState(false);

  return (
    <Popover opened={abierto} onChange={setAbierto} position="bottom-start" withArrow shadow="md">
      <Popover.Target>
        <Button
          variant="default"
          onClick={() => setAbierto((o) => !o)}
          title="Elegir icono de la categoría"
          style={{ fontSize: 18, width: 52 }}
        >
          {value ?? '📁'}
        </Button>
      </Popover.Target>
      <Popover.Dropdown p="xs">
        <Text fz="xs" c="dimmed" mb={4}>Elige un icono</Text>
        <ScrollArea.Autosize mah={220} type="auto">
          <SimpleGrid cols={8} spacing={4}>
            {PALETA.map((e) => (
              <Button
                key={e}
                variant={value === e ? 'filled' : 'subtle'}
                color="gray"
                p={0}
                style={{ fontSize: 18, width: 34, height: 34 }}
                onClick={() => {
                  onChange(e);
                  setAbierto(false);
                }}
              >
                {e}
              </Button>
            ))}
          </SimpleGrid>
        </ScrollArea.Autosize>
        <Button
          variant="subtle"
          color="gray"
          size="compact-xs"
          fullWidth
          mt={6}
          onClick={() => {
            onChange(null);
            setAbierto(false);
          }}
        >
          Sin icono (usar 📁)
        </Button>
      </Popover.Dropdown>
    </Popover>
  );
}
