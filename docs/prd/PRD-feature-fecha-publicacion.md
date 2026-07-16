# PRD — Feature: Fecha de publicación de los links

**Proyecto:** Organizador Personal de Medios
**Versión del feature:** 1.0 (v1.3 del producto)
**Estado:** En implementación
**Depende de:** Flujo de links (RF-09) y motor yt-dlp del PRD "Descarga directa" (reutiliza `tools/yt-dlp.exe`)

---

## 1. Resumen

Obtener la **fecha en que se publicó originalmente** el contenido detrás de un link (cuándo se subió ese reel/video a la plataforma) y guardarla en la base de datos, tanto para links nuevos como para los que **ya están en el inbox**. La fecha se muestra en la biblioteca y el inbox, y se puede obtener por link (bajo demanda) o en lote para ponerse al día.

---

## 2. Problema

Hoy la app solo conoce la **fecha de ingreso** (cuándo el link entró a la app), que no dice nada sobre qué tan viejo es el contenido. Saber la fecha de publicación ayuda a ordenar, decidir relevancia ("esto es de hace 3 años") y contextualizar el contenido guardado. Esa fecha no está en la URL: vive en la plataforma y hay que consultarla.

---

## 3. Objetivos

1. Guardar la fecha de publicación de un link cuando esté disponible.
2. Poder actualizar en lote los links que ya están en el inbox, sin bloquear la app.
3. Comunicar con honestidad cuándo la fecha no se pudo obtener (y no reintentar a ciegas).

### No-objetivos (de esta versión)
- Guardar otros metadatos (título real, autor, duración) — candidato inmediato a v2 (el mismo JSON de yt-dlp los trae).
- Resolver acortadores (bit.ly) para llegar al contenido real.
- Actualización automática en segundo plano al abrir la app (se hace **solo bajo demanda**, como la limpieza de duplicados).
- Descarga masiva "agresiva": el lote va con pausa entre links para no provocar bloqueos de plataforma.

---

## 4. Cómo se obtiene la fecha

Requiere red (no es local-first en ese instante, como el dictado y la descarga). Dos vías, en orden:

1. **yt-dlp en modo metadatos** (principal): `yt-dlp --dump-single-json --skip-download` devuelve un JSON con `upload_date` (AAAAMMDD), `timestamp` (unix) o `release_timestamp`. Cubre cientos de plataformas y reutiliza el motor ya instalado en `tools/`. **No descarga el video**, solo consulta.
2. **Open Graph / JSON-LD** (respaldo, para links que no son video): un GET al HTML y se leen `<meta property="article:published_time">` o `"datePublished"` (JSON-LD). Sin librería nueva (HttpClient + regex).

Resultado tipificado en tres estados:
- **Obtenida:** se encontró la fecha → se guarda.
- **Sin fecha:** la consulta funcionó pero la plataforma no expone fecha → se marca "consultado" para no reintentar.
- **Fallo:** error de red/transitorio → **no** se marca consultado (se puede reintentar después).

---

## 5. Experiencia de usuario

### 5.1 Por link (bajo demanda)
- Botón/acción "📅 Obtener fecha" en cada link (inbox, pendientes) y en la biblioteca.
- Al obtenerla, se muestra junto al elemento ("Publicado: 12 mar 2024").
- Si no se pudo, aviso discreto ("Sin fecha disponible" / "No se pudo consultar — reintentar").

### 5.2 En lote (poner al día el inbox)
- Botón "📅 Actualizar fechas" en la página de Links.
- Recorre los links **que aún no se consultaron**, con **una pausa entre cada uno** (throttle) para no gatillar límites de la plataforma. Es un trabajo en **segundo plano con progreso** ("Procesando 34 de 210…") y **cancelable**.
- Resumen al terminar: "Listo: 180 con fecha, 22 sin fecha, 8 fallidos (puedes reintentar)".

### 5.3 Visualización
- La fecha de publicación aparece en la tarjeta del elemento en la biblioteca y en el visor del inbox, distinta de la fecha de ingreso.

---

## 6. Requisitos funcionales

| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-FP01 | Extracción de fecha vía yt-dlp (metadatos, sin descargar) | Must |
| RF-FP02 | Respaldo Open Graph/JSON-LD para links sin video | Should |
| RF-FP03 | Guardado de la fecha en BD (columna nueva, nullable) | Must |
| RF-FP04 | Obtención por link bajo demanda | Must |
| RF-FP05 | Actualización en lote de los links no consultados, en segundo plano con progreso y cancelable | Must |
| RF-FP06 | Throttle configurable entre links del lote | Must |
| RF-FP07 | No reintentar links ya consultados (marca "consultado"); los fallos SÍ se reintentan | Must |
| RF-FP08 | Mostrar la fecha de publicación en inbox y biblioteca | Must |
| RF-FP09 | Captura oportunista de la fecha al descargar/convertir (gratis) | Could (v2) |
| RF-FP10 | Guardar también título/autor | Won't (v1) |

---

## 7. Consideraciones técnicas

- **Esquema:**
```
items
+ fecha_publicacion            DATETIME NULL   -- fecha de publicación original
+ fecha_publicacion_consultada BOOLEAN         -- ¿ya intentamos obtenerla? (evita reintentos ciegos)
```
- El lote reutiliza el patrón singleton + polling de la descarga directa (una operación a la vez, cancelable, con progreso), pero itera N links con `Task.Delay` de throttle entre cada uno.
- La extracción se abstrae tras un puerto `IMetadataExtractor` (Clean Architecture); la implementación con yt-dlp + HttpClient vive en Infrastructure y reutiliza `DescargaSettings.RutaHerramientas`.
- Para links convertidos a video, la URL de origen (`url_origen`) también sirve para consultar.

---

## 8. Criterios de aceptación

1. En un link de un video público, pulso "Obtener fecha" y aparece la fecha de publicación real.
2. En un link a una página sin fecha, se marca "sin fecha" y no se vuelve a intentar en el lote.
3. Pulso "Actualizar fechas", veo el progreso, puedo cancelar, y al terminar veo el resumen con obtenidas/sin fecha/fallidos.
4. Un link con fallo de red queda disponible para reintentar (no se marca consultado).
5. La fecha de publicación se ve en la biblioteca, distinta de la fecha de ingreso.

---

## 9. Preguntas abiertas

1. ¿Ordenar la biblioteca por fecha de publicación como opción (además de por fecha de clasificación)? (candidato menor)
2. ¿Throttle por defecto? Propuesta: 1.5 s entre links.
