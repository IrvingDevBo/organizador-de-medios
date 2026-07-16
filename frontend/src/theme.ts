import { createTheme } from '@mantine/core';

/**
 * CONCEPTO: theming centralizado de Mantine.
 * QUÉ: un único objeto de tema define el color primario, el radio de bordes
 * y la fuente para TODA la app. Los componentes de Mantine lo consumen
 * automáticamente vía el MantineProvider (ver main.tsx).
 * POR QUÉ: cambiar el look global (ej. otro color primario) se hace aquí en
 * un solo lugar, en vez de tocar cada componente.
 */
export const theme = createTheme({
  primaryColor: 'blue',
  defaultRadius: 'md',
  fontFamily: "'Segoe UI', system-ui, sans-serif",
  headings: { fontFamily: "'Segoe UI', system-ui, sans-serif" },
});
