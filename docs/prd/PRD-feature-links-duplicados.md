# PRD — Feature: Eliminación de links duplicados en el inbox

**Proyecto:** Organizador Personal de Medios
**Versión del feature:** 1.0
**Estado:** Propuesto
**Depende de:** Flujo de ingreso de links (RF-09 del PRD principal)

---

## 1. Resumen

Evitar que el inbox acumule **links duplicados**: al ingresar links (pegado manual o import de chat), la app detecta URLs que ya existen — en el inbox, en pendientes o ya clasificadas — y las descarta automáticamente, informando cuántas se omitieron. Adicionalmente, una acción de limpieza permite deduplicar links que ya estén repetidos en el inbox actual.

---

## 2. Problema

El mismo link llega varias veces: te lo reenvían en distintos chats, lo pegas dos veces sin darte cuenta, o importas dos exports de chat que se solapan. Cada duplicado en el inbox es trabajo repetido en el flujo de revisión — o peor, el mismo contenido clasificado dos veces con datos distintos. El sistema debe garantizar que **cada URL exista una sola vez**.

---

## 3. Objetivos

1. Que sea imposible que la misma URL entre dos veces al sistema.
2. Deduplicar sin intervención del usuario, pero informándole siempre lo que se omitió.
3. Limpiar duplicados preexistentes en el inbox con una sola acción.

### No-objetivos
- Deduplicación de **archivos** (videos/imágenes repetidos por contenido/hash): es otro problema, candidato a feature aparte.
- Detectar que dos URLs *distintas* apuntan al mismo contenido (ej. el mismo video subido a dos plataformas).

---

## 4. Qué cuenta como duplicado — normalización de URLs

Dos links son duplicados si sus URLs **normalizadas** son idénticas. La normalización aplica, en orden:

1. Minúsculas en esquema y dominio (`HTTPS://WWW.Sitio.com` → `https://www.sitio.com`).
2. Quitar barra final (`/video/123/` = `/video/123`).
3. Quitar parámetros de tracking conocidos: `utm_*`, `fbclid`, `igsh`, `si`, `feature`, `ref`, y similares (lista mantenible en configuración). **Los parámetros que identifican contenido se conservan** (ej. `?v=` de YouTube).
4. Equivalencias por plataforma cuando sean triviales y seguras: `youtu.be/XYZ` = `youtube.com/watch?v=XYZ`; `m.` y `www.` tratados como el mismo host.

> Nota: los acortadores genéricos (bit.ly, etc.) **no** se resuelven en v1 (requeriría peticiones de red); dos acortadores distintos hacia el mismo destino contarán como URLs distintas.

---

## 5. Experiencia de usuario

### 5.1 Deduplicación al ingresar links
1. El usuario pega texto con URLs o importa un export de chat.
2. La app extrae las URLs, las normaliza, y descarta: (a) duplicados dentro del mismo lote, y (b) URLs que ya existen en el sistema (inbox, pendientes o clasificadas).
3. Resumen visible al terminar:
   > "Se agregaron **12** links. Se omitieron **5** duplicados (3 ya estaban en tu inbox, 2 ya fueron clasificados)."
4. Opcional (expandible): ver la lista de los omitidos, y para los ya clasificados, un enlace directo al elemento en la biblioteca.

### 5.2 Limpieza de duplicados existentes
- Botón **"Eliminar duplicados"** en la vista de links del inbox.
- La app agrupa por URL normalizada, conserva **el más antiguo** de cada grupo (primero en llegar) y elimina el resto.
- Confirmación previa con el conteo: "Se encontraron 8 links duplicados. ¿Eliminarlos?" — y resumen al terminar.
- Si un duplicado a eliminar ya tiene datos parciales (descripción o estrellas puestas sin clasificar aún) y el conservado no, los datos se **trasladan** al conservado en lugar de perderse.

### 5.3 Regla permanente
- La restricción es de sistema, no solo de UI: cualquier vía futura de ingreso de links pasa por la misma normalización y verificación de unicidad.

---

## 6. Requisitos funcionales

| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-DUP01 | Normalización de URLs según reglas de la sección 4 | Must |
| RF-DUP02 | Descarte automático de duplicados al ingresar (dentro del lote y contra todo el sistema) | Must |
| RF-DUP03 | Resumen de agregados vs. omitidos tras cada ingreso | Must |
| RF-DUP04 | Restricción de unicidad a nivel de base de datos (columna `url_normalizada` UNIQUE) | Must |
| RF-DUP05 | Acción "Eliminar duplicados" sobre el inbox actual, conservando el más antiguo | Must |
| RF-DUP06 | Confirmación previa y resumen posterior en la limpieza | Must |
| RF-DUP07 | Traslado de datos parciales (descripción/estrellas) al conservar un duplicado | Should |
| RF-DUP08 | Lista expandible de omitidos con enlace al elemento ya clasificado | Should |
| RF-DUP09 | Lista de parámetros de tracking configurable | Could |

---

## 7. Consideraciones técnicas

- **Cambio de esquema:**

```
items
+ url_normalizada  TEXT NULL UNIQUE   -- solo para tipo 'link' y videos convertidos (url_origen)
```

- La unicidad en BD (RF-DUP04) es la red de seguridad: aunque la UI fallara, el INSERT de un duplicado es rechazado y se maneja como "omitido".
- La comparación contra elementos **ya clasificados** incluye los videos convertidos desde link (campo `url_origen` del PRD link→video): si te reenvían un link cuyo video ya guardaste, la app te lo dice en el resumen en lugar de dejarte clasificarlo de nuevo.
- **Migración:** al instalar el feature con datos existentes, se calcula `url_normalizada` para todos los links actuales y se ejecuta una pasada de deduplicación asistida (misma UI de la sección 5.2).

---

## 8. Criterios de aceptación

1. Pego tres veces el mismo link (una con `?utm_source=whatsapp`, otra con `/` final): entra **una sola vez** y el resumen reporta 2 omitidos.
2. Pego un link cuyo video ya descargué y guardé: se omite y el resumen me permite saltar al elemento en la biblioteca.
3. Importo dos exports de chat que se solapan: los links repetidos entre ambos entran una sola vez.
4. Con duplicados preexistentes en el inbox, pulso "Eliminar duplicados", confirmo, y queda exactamente uno por URL (el más antiguo), sin perder descripciones parciales.
5. `youtu.be/ABC` y `youtube.com/watch?v=ABC` cuentan como el mismo link.

---

## 9. Preguntas abiertas

1. Al conservar un duplicado, ¿prefieres el más **antiguo** (propuesto) o el más reciente?
2. ¿Quieres que la limpieza de duplicados corra automáticamente al abrir la app, o solo bajo demanda con el botón?
