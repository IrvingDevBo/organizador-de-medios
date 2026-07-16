/**
 * Configuración de PostCSS requerida por Mantine.
 * - postcss-preset-mantine: habilita mixins (ej. light-dark(), rem()) que
 *   usan los estilos de Mantine.
 * - postcss-simple-vars: expone los breakpoints de Mantine como variables
 *   de CSS para usarlos en media queries.
 */
module.exports = {
  plugins: {
    'postcss-preset-mantine': {},
    'postcss-simple-vars': {
      variables: {
        'mantine-breakpoint-xs': '36em',
        'mantine-breakpoint-sm': '48em',
        'mantine-breakpoint-md': '62em',
        'mantine-breakpoint-lg': '75em',
        'mantine-breakpoint-xl': '88em',
      },
    },
  },
};
