/**
 * CONCEPTO: tipos compartidos de TypeScript espejo de los DTOs del backend.
 * POR QUÉ: si la API cambia, se actualiza AQUÍ y el compilador señala todos
 * los componentes afectados. Es el "contrato" tipado del frontend.
 * (Los tipos específicos de cada feature viven dentro de su carpeta;
 * estos son transversales porque los usan inbox, links y biblioteca.)
 */

export type TipoItem = 'video' | 'imagen' | 'link' | 'archivo';
export type EstadoItem = 'inbox' | 'pendiente' | 'clasificado' | 'faltante';

export interface MediaItem {
  id: number;
  tipo: TipoItem;
  nombre: string;
  rutaActual: string | null;
  url: string | null;
  categoriaId: number | null;
  categoriaNombre: string | null;
  estrellas: number | null;
  estado: EstadoItem;
  fechaIngreso: string;
  fechaClasificacion: string | null;
  previsualizable: boolean;
  extension: string | null;
  // v1.1 — PRD formato híbrido + link→video
  descripcion: string | null;
  etiquetas: string[];
  urlOrigen: string | null;
  // v1.3 — fecha de publicación original
  fechaPublicacion: string | null;
  fechaPublicacionConsultada: boolean;
}

/** v1.1 — etiqueta global con conteo de uso (RF-F07/RF-B08). */
export interface Etiqueta {
  nombre: string; // forma normalizada (para búsquedas #nombre)
  display: string; // forma que se muestra
  conteo: number;
}

export interface Categoria {
  id: number;
  nombre: string;
  carpeta: string;
  cantidadItems: number;
  icono: string | null; // v1.8: emoji de la categoría (null = 📁 genérico)
}
