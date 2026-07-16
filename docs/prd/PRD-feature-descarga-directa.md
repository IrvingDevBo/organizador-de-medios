# PRD — Feature: Descargar y guardar el video del link

**Proyecto:** Organizador Personal de Medios
**Versión del feature:** 1.1
**Estado:** Propuesto
**Depende de:** PRD "Convertir link en video" (comparte el flujo de conversión link→video)
**Relación:** Este feature agrega la vía **automática** de obtener el archivo; el botón "Agregar video" (adjuntar manualmente) se mantiene como vía alternativa y como respaldo cuando la descarga falla.

---

## 1. Resumen

Al estar clasificando un **link** en el inbox (o en la cola de pendientes), ofrecer un botón **"Descargar y guardar"** que ejecuta la acción completa en un solo paso: descarga el video de la URL, lo convierte en elemento tipo video con la clasificación ya elegida (categoría, estrellas, descripción), lo mueve a la carpeta de su categoría y registra la URL como origen.

**Regla central:** el botón está **deshabilitado hasta que el link tenga categoría asignada** (la clasificación se completa *antes* de descargar). Si la descarga tiene éxito, se avisa y el guardado ocurre automáticamente. Si el link **no contiene un video** o la **descarga no fue posible**, se avisa con el mensaje correspondiente y **no se guarda nada**: el link queda intacto con su clasificación aún en pantalla, y el usuario puede proceder con el **guardado normal como link** (botón de guardar habitual) o adjuntar el archivo manualmente.

---

## 2. Problema

El flujo de "Agregar video" requiere que el usuario ya tenga el archivo: salir de la app, descargar el video con otra herramienta, volver, y adjuntarlo. Para el caso más común — un link de video de redes sociales recibido por WhatsApp — eso es fricción pura. La app debería intentar la descarga por sí misma y solo caer al flujo manual cuando no sea posible.

---

## 3. Objetivos

1. Convertir un link de video en archivo clasificable con **un solo clic**, sin salir de la app.
2. Comunicar de forma inequívoca el resultado: éxito, "no es un video", o "no se pudo descargar" (con motivo cuando se conozca).
3. Nunca dejar el sistema en estado intermedio: si algo falla, el link permanece exactamente como estaba.

### No-objetivos
- Descargar contenido que no sea video (imágenes, audios, artículos): fuera de alcance de v1.
- Descarga masiva de todos los links pendientes en lote (candidato a v2).
- Elegir calidad/resolución manualmente (v1 descarga la mejor disponible en mp4, con tope configurable).
- Evadir contenido con DRM, privado o que requiera login: explícitamente no se hace.

---

## 4. Experiencia de usuario

### 4.1 Punto de entrada y habilitación
En la pantalla de clasificación de un link, junto a las acciones existentes, aparece el botón **"Descargar y guardar"**.

- **Deshabilitado** mientras el link no tenga **categoría** asignada (tooltip: "Elige una categoría primero").
- Estrellas y descripción son opcionales, como siempre; si están puestas, se guardan con el video.
- El botón de **guardado normal como link** sigue presente en todo momento.

### 4.2 Flujo exitoso (descargar y guardar en un paso)
1. El usuario asigna categoría (y opcionalmente estrellas/descripción) al link.
2. Pulsa **"Descargar y guardar"**.
3. El botón pasa a estado de progreso: spinner + porcentaje si está disponible ("Descargando… 43%"). Se puede cancelar.
4. Al completarse la descarga, la app ejecuta el guardado automáticamente: el archivo se mueve a `{carpeta_organizada}/{categoría}/`, el elemento cambia `link → video` conservando `url_origen`, y hereda estrellas y descripción ya ingresadas. (Reglas de movimiento y atomicidad idénticas al PRD link→video.)
5. Se muestra el **aviso de éxito** ("✔ Video descargado y guardado en *Cocina*") y la app avanza al siguiente elemento del inbox.
6. Si el usuario cancela durante la descarga, se limpia el archivo parcial y el link queda como estaba, con su clasificación aún en pantalla.

### 4.3 Caso: el link no es un video
- Antes o durante el intento, si la app determina que la URL **no contiene un video** (es un artículo, una imagen, un perfil, etc.), muestra el mensaje:
  > **"Este link no contiene un video."**
- El link permanece intacto y clasificable como link. El botón "Agregar video" sigue disponible por si el usuario tiene el archivo por otra vía.

### 4.4 Caso: no se pudo descargar
- Si la URL sí parece ser un video pero la descarga falla (plataforma bloqueada, contenido privado/eliminado, requiere login, DRM, error de red, timeout), se muestra:
  > **"No fue posible descargar el video."**
- Cuando el motivo se conozca, se agrega en segunda línea, en lenguaje simple: *"El contenido es privado o fue eliminado"*, *"La plataforma no permite la descarga"*, *"Falló la conexión — puedes reintentar"*.
- **No se guarda nada**: el link permanece en pantalla con su clasificación (categoría/estrellas/descripción) intacta.
- Acciones ofrecidas en el mismo aviso: **Reintentar**, **Agregar video manualmente** (atajo al flujo del otro PRD), o simplemente cerrar el aviso y usar el **guardado normal como link**, que aprovecha la clasificación ya ingresada.

### 4.5 Reglas de interacción
- **Una descarga a la vez** en v1 (simplifica estados y errores).
- **Cancelable**: cancelar limpia el archivo parcial y no deja rastro.
- **Timeout**: si no hay progreso en N segundos (configurable, sugerido 60 s), se aborta con el mensaje de fallo y opción de reintentar.
- Tamaño máximo configurable (sugerido 500 MB) para evitar descargas accidentales enormes; al excederlo, se aborta con mensaje explicativo.

---

## 5. Requisitos funcionales

| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-D01 | Botón "Descargar y guardar" en la clasificación de links, deshabilitado sin categoría | Must |
| RF-D02 | Descarga del video de la URL al área temporal de la app | Must |
| RF-D03 | Indicador de progreso y posibilidad de cancelar | Must |
| RF-D04 | Guardado automático tras la descarga exitosa (mover + convertir a video + heredar clasificación) con aviso de éxito | Must |
| RF-D05 | Detección de "no es un video" con mensaje específico | Must |
| RF-D06 | Mensaje de "no fue posible descargar", con motivo cuando se conozca | Must |
| RF-D07 | En fallo: no guardar nada, conservar la clasificación en pantalla, y ofrecer Reintentar / Agregar-manual / guardado normal como link | Must |
| RF-D08 | Rollback total en cancelación o fallo (link intacto, sin archivos huérfanos) | Must |
| RF-D09 | Timeout y tamaño máximo configurables | Should |
| RF-D10 | Registrar en BD los intentos fallidos por link (para no reintentar a ciegas) | Could |
| RF-D11 | Descarga en lote de links pendientes | Won't (v1) |

---

## 6. Consideraciones técnicas

### 6.1 Motor de descarga
- Usar **yt-dlp** invocado por el backend local: es el estándar de facto, soporta cientos de plataformas (YouTube, Instagram, TikTok, Facebook, X, etc.), reporta progreso parseable y distingue tipos de error.
- Detección "no es un video": ejecutar primero la fase de extracción de metadatos (sin descargar); si no se identifica un stream de video, responder RF-D05 sin iniciar descarga.
- Formato objetivo: mp4 (mejor calidad ≤ tope configurado), con remux/merge de audio+video cuando la plataforma los sirva separados (requiere **ffmpeg** instalado; verificar y avisar en el arranque de la app si falta).
- La descarga va a un **área temporal** (`{datos_app}/descargas_tmp/`); solo al confirmar la clasificación el archivo se mueve a la carpeta de la categoría. Limpieza de temporales huérfanos al iniciar la app.

### 6.2 Mapeo de errores de yt-dlp a mensajes de usuario
| Error técnico (ejemplos) | Mensaje al usuario |
|--------------------------|--------------------|
| No video formats / unsupported URL sin video | "Este link no contiene un video" |
| Private video / removed / unavailable | "El contenido es privado o fue eliminado" |
| Login required / age-restricted | "El contenido requiere iniciar sesión; no es posible descargarlo" |
| DRM | "La plataforma no permite la descarga" |
| Errores de red / timeout | "Falló la conexión — puedes reintentar" |
| Cualquier otro | "No fue posible descargar el video" (genérico) |

### 6.3 Mantenimiento y honestidad del feature
- yt-dlp requiere **actualizaciones frecuentes** porque las plataformas cambian; la app debe exponer un botón/aviso "actualizar motor de descarga" cuando las fallas se vuelvan recurrentes.
- **Aviso importante:** algunas plataformas prohíben la descarga en sus términos de servicio, y la tasa de éxito varía por plataforma y en el tiempo. El diseño asume que la descarga **fallará con frecuencia en algunos sitios** — por eso el fallo es un estado de primera clase con salida clara al flujo manual, no una excepción rara.

### 6.4 Cambios de esquema (opcional, RF-D10)
```
intentos_descarga
- id        INTEGER PK
- item_id   INTEGER FK
- fecha     DATETIME
- resultado TEXT   -- 'exito' | 'no_es_video' | 'fallo'
- motivo    TEXT NULL
```

---

## 7. Criterios de aceptación

1. Con un link sin categoría, el botón "Descargar y guardar" está deshabilitado con tooltip explicativo.
2. Asigno *Cocina* ★★★★ y una descripción a un link de video público, pulso "Descargar y guardar", veo el progreso, recibo el aviso de éxito, y verifico que el video está en `Organizado\Cocina\`, figura como video en la biblioteca con la URL de origen, heredó estrellas y descripción, y la app avanzó al siguiente elemento.
3. Con un link a un artículo de texto ya categorizado, recibo "Este link no contiene un video", no se guarda nada, mi clasificación sigue en pantalla, y puedo guardarlo como link con el botón normal sin re-ingresar nada.
4. Con un link a un video privado/eliminado, recibo "No fue posible descargar el video" con el motivo, y las tres salidas (Reintentar, agregar manual, guardar como link) funcionan.
5. Cancelo una descarga a la mitad: no queda ningún archivo temporal y el link está intacto con su clasificación en pantalla.

---

## 8. Preguntas abiertas

1. ¿Tope de calidad por defecto? Propuesta: 1080p máximo (balance calidad/espacio para contenido de redes sociales).

> Resuelto en v1.1: la clasificación ocurre *antes* de la descarga (el botón exige categoría) y el guardado es automático al completarse — decisión del usuario, elimina el estado intermedio "descargado pero sin clasificar".
