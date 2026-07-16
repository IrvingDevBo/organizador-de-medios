# PRD — Feature: Búsqueda por descripción en la biblioteca

**Proyecto:** Organizador Personal de Medios
**Versión del feature:** 1.0
**Estado:** Propuesto
**Depende de:** PRD "Descripción con dictado por voz" y PRD "Formato híbrido de descripción"
**Nota:** Este PRD reemplaza y amplía el requisito RF-V06 que estaba embebido en el PRD de dictado por voz.

---

## 1. Resumen

Ampliar la biblioteca para que la búsqueda incluya el contenido de las **descripciones** y las **etiquetas (hashtags)** de los elementos, combinable con los filtros ya existentes (categoría, estrellas, tipo).

---

## 2. Problema

Los filtros de categoría y estrellas responden "qué tipo de cosa es", pero no "cuál era exactamente". Con descripciones y etiquetas ya capturadas (features anteriores), la biblioteca debe poder explotarlas: si el usuario describió un video como "salteñas de la feria #receta #masa", tiene que poder encontrarlo escribiendo "salteñas" o filtrando por `#masa`, sin recorrer toda la categoría Cocina.

---

## 3. Objetivos

1. Encontrar cualquier elemento descrito en menos de 5 segundos desde la biblioteca.
2. Que texto, etiquetas y filtros existentes se combinen entre sí (búsqueda compuesta).
3. Resultados instantáneos mientras se escribe (sin botón "buscar").

### No-objetivos
- Búsqueda semántica o por similitud (solo coincidencia de texto).
- Búsqueda dentro del contenido de los archivos (OCR, transcripción).
- Ordenamiento por relevancia avanzado (v1: coincidencias ordenadas por fecha de clasificación).

---

## 4. Experiencia de usuario

### 4.1 Barra de búsqueda
- Una única barra de búsqueda en la parte superior de la biblioteca.
- Busca simultáneamente en: **descripción**, **nombre de archivo**, **URL** (links) y **etiquetas**.
- Resultados en vivo con *debounce* (~250 ms) mientras se escribe.
- Los términos encontrados se resaltan en los resultados.

### 4.2 Sintaxis simple
| Entrada | Comportamiento |
|---------|----------------|
| `salteñas` | Coincidencia parcial, sin distinguir mayúsculas ni acentos, en todos los campos de texto |
| `salteñas masa` | Ambos términos deben aparecer (AND implícito) |
| `#receta` | Filtra solo por la etiqueta exacta `receta` |
| `#receta horno` | Etiqueta `receta` Y texto "horno" |

### 4.3 Filtros por etiqueta clicables
- Cada elemento de la biblioteca muestra sus etiquetas como chips clicables.
- Clic en un chip = agrega `#etiqueta` a la búsqueda actual.
- Panel lateral (o desplegable) con las etiquetas más usadas y su conteo, como acceso rápido.

### 4.4 Combinación con filtros existentes
- La búsqueda se suma a los filtros de categoría, estrellas y tipo (RF-11 del PRD principal): ej. categoría *Cocina* + ★4 o más + `#masa`.
- Un indicador muestra los filtros activos y permite limpiarlos individualmente o todos a la vez.

### 4.5 Estado vacío
- Sin resultados: mensaje claro + sugerencia de quitar filtros ("No hay resultados para `#masa` en Trabajo — ¿buscar en todas las categorías?").

---

## 5. Requisitos funcionales

| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-B01 | Búsqueda por texto en descripción, nombre de archivo y URL | Must |
| RF-B02 | Búsqueda insensible a mayúsculas y acentos | Must |
| RF-B03 | Sintaxis `#etiqueta` para filtrar por etiqueta exacta | Must |
| RF-B04 | Múltiples términos = AND implícito | Must |
| RF-B05 | Combinable con filtros de categoría, estrellas y tipo | Must |
| RF-B06 | Resultados en vivo con debounce | Must |
| RF-B07 | Chips de etiqueta clicables en cada elemento | Should |
| RF-B08 | Panel de etiquetas más usadas con conteo | Should |
| RF-B09 | Resaltado de términos encontrados en resultados | Should |
| RF-B10 | Sugerencia inteligente en estado vacío (ampliar búsqueda) | Could |

---

## 6. Consideraciones técnicas

- **v1:** consultas `LIKE` sobre SQLite con columnas normalizadas auxiliares (`descripcion_normalizada` sin acentos/minúsculas) para RF-B02. Con volumen personal (miles de elementos), el rendimiento es más que suficiente.
- **Mejora futura:** migrar a **SQLite FTS5** si el volumen crece o se quiere ranking de relevancia; la API de búsqueda del backend debe diseñarse para que ese cambio sea interno (un endpoint `GET /api/items?q=...&tags=...&categoria=...&estrellas_min=...`).
- Las etiquetas se filtran vía JOIN con `item_etiquetas` (esquema del PRD de formato).

---

## 7. Criterios de aceptación

1. Busco "salteñas" y encuentro el video descrito como "salteñas de la feria #receta #masa", aunque yo escriba "saltenas" sin ñ... (con normalización, "saltenas" también lo encuentra).
2. Escribo `#masa` y solo aparecen elementos con esa etiqueta exacta.
3. Combino categoría *Cocina* + ★4+ + `#masa` y el resultado respeta los tres filtros.
4. Hago clic en el chip `#receta` de un elemento y la búsqueda se actualiza al instante.
5. Los resultados se actualizan mientras escribo, sin pulsar Enter.

---

## 8. Preguntas abiertas

1. ¿Quieres poder guardar búsquedas frecuentes (ej. "Cocina + #masa") como accesos directos?
2. En el estado vacío, ¿prefieres que la app amplíe la búsqueda automáticamente o solo lo sugiera?
