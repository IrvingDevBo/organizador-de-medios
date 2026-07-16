# PRD — Feature: Convertir link en video (subir el video de un link)

**Proyecto:** Organizador Personal de Medios
**Versión del feature:** 1.0
**Estado:** Propuesto
**Depende de:** Flujo pendiente/clasificar-ahora de links (RF-10 del PRD principal)

---

## 1. Resumen

Al clasificar un **link**, ofrecer un botón **"Agregar video"** que permite adjuntar el archivo de video correspondiente a ese link. Al hacerlo, el elemento **deja de ser un link y pasa a ser un video**: se clasifica el archivo (categoría, estrellas, descripción), se mueve físicamente a la carpeta de su categoría, y la URL original se conserva como metadato de origen.

---

## 2. Problema

Los links son frágiles: el contenido puede ser borrado de la plataforma, hacerse privado o requerir login. Un link clasificado como "★★★★★ Cocina" puede estar muerto cuando el usuario lo necesite. Cuando el usuario ya descargó (o puede descargar) el video del link, tiene sentido que el sistema guarde **el archivo** — que es permanente y reproducible dentro de la app — en lugar del link. Hoy el flujo no ofrece ese camino: habría que descartar el link y meter el archivo al inbox por separado, perdiendo la conexión entre ambos.

---

## 3. Objetivos

1. Convertir un link en video en una sola acción dentro del flujo de clasificación, sin salir de la pantalla.
2. Conservar la trazabilidad: el video resultante recuerda de qué URL vino.
3. Que el video convertido se comporte exactamente igual que cualquier otro video (reproducción, biblioteca, reclasificación).

### No-objetivos
- **Descarga automática del video desde la URL.** La app no descarga contenido de plataformas (complejidad técnica y de términos de servicio); el usuario obtiene el archivo por su cuenta. Candidato a evaluarse en el futuro.
- Adjuntar múltiples archivos a un mismo link.
- Adjuntar imágenes a un link (v1 solo video; extensible después).

---

## 4. Experiencia de usuario

### 4.1 Punto de entrada
En la pantalla de clasificación de un link (tanto desde el inbox como desde la cola de **pendientes**), junto a las opciones existentes aparece el botón **"Agregar video"**.

### 4.2 Flujo de conversión
1. El usuario pulsa **"Agregar video"**.
2. Se abre un selector de archivo (y/o zona de arrastrar-y-soltar) filtrado a formatos de video soportados (`.mp4`, `.webm`, `.mov`).
3. Al seleccionar el archivo, la vista del link se reemplaza por el **reproductor de video** con el archivo elegido, para verificar que es el correcto.
4. La pantalla ahora muestra: el video reproducible, la URL original visible como "Origen", y los controles normales de clasificación (categoría, estrellas, descripción dictable).
5. Al confirmar la clasificación:
   - El archivo se **mueve** a `{carpeta_organizada}/{categoría}/` (mismas reglas de movimiento y colisión del PRD principal).
   - El elemento cambia `tipo: link → video` en la BD, conservando la URL en `url_origen`.
   - El link desaparece del inbox/pendientes como link: ahora es un video clasificado.
6. Botón **"Quitar video"** disponible antes de confirmar, por si se eligió el archivo equivocado (vuelve a la vista de link).

### 4.3 Reglas de interacción
- El flujo original del link sigue intacto: "Agregar video" es opcional; se puede seguir clasificando el link como link, o dejarlo pendiente.
- Si el archivo elegido está **dentro del inbox**, la conversión además lo saca de la lista de elementos por clasificar (evita clasificarlo dos veces).
- En la biblioteca, un video convertido muestra un indicador de "origen: link" con la URL clicable.

### 4.4 Casos borde
| Situación | Comportamiento |
|-----------|----------------|
| El archivo elegido ya existe en la carpeta destino con el mismo nombre | Renombrado con sufijo incremental (regla general del PRD principal) |
| El archivo elegido ya está clasificado en la app | Advertir y ofrecer vincular la URL a ese elemento existente en lugar de duplicar |
| Formato de video no soportado para previsualizar | Permitir la conversión igualmente, marcado como "no previsualizable" |
| El usuario cancela a mitad del flujo | No se mueve ningún archivo; el link queda intacto en su estado anterior |
| Falla el movimiento del archivo | El elemento permanece como link; ningún cambio parcial en la BD |

---

## 5. Requisitos funcionales

| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-L01 | Botón "Agregar video" en la clasificación de links (inbox y pendientes) | Must |
| RF-L02 | Selector de archivo filtrado a formatos de video soportados | Must |
| RF-L03 | Previsualización del video elegido antes de confirmar | Must |
| RF-L04 | Conversión atómica link→video al clasificar: mover archivo + actualizar tipo + conservar URL como origen | Must |
| RF-L05 | Botón "Quitar video" antes de confirmar | Must |
| RF-L06 | Si el archivo proviene del inbox, removerlo de la lista de pendientes por clasificar | Must |
| RF-L07 | Indicador y URL de origen visibles en la biblioteca para videos convertidos | Should |
| RF-L08 | Zona de arrastrar-y-soltar además del selector | Should |
| RF-L09 | Detección de archivo ya clasificado, con opción de vincular en vez de duplicar | Could |
| RF-L10 | Soporte de imágenes como adjunto de link (extensión futura) | Won't (v1) |

---

## 6. Consideraciones técnicas

- **Selección de archivo:** al ser una app local, hay dos vías: (a) `<input type="file">` estándar — el backend recibe el archivo subido y lo escribe en destino; o (b) un explorador de archivos propio servido por el backend, que permite elegir por **ruta** y hacer un `move` real sin duplicar bytes. Recomendación: **(b) para archivos ya en disco** (especialmente los del inbox, que es el caso típico), con (a) como respaldo. Con (a), tras escribir el archivo en destino habría que considerar el original: v1 puede simplemente informar la ruta duplicada.
- **Atomicidad:** misma regla del PRD principal — mover primero, escribir BD después; revertir si falla.
- **Cambios de esquema:**

```
items
+ url_origen  TEXT NULL   -- URL original cuando un video/imagen proviene de un link
```

  (El campo `url` existente se limpia o se migra a `url_origen` al convertir; definir en implementación una sola convención.)

---

## 7. Criterios de aceptación

1. Clasificando un link de la cola de pendientes, pulso "Agregar video", elijo un `.mp4` de mi inbox, lo veo reproducirse, le asigno *Cocina* ★★★★ y una descripción dictada, y confirmo.
2. Verifico que: el archivo está en `Organizado\Cocina\`, ya no aparece en el inbox, y en la biblioteca figura como **video** con la URL original visible.
3. El link ya no existe como elemento pendiente.
4. Si elijo el archivo equivocado, "Quitar video" me devuelve a la vista del link sin efectos secundarios.
5. Si cancelo todo, el link sigue pendiente exactamente como estaba.

---

## 8. Preguntas abiertas

1. ¿El caso típico será elegir un archivo que **ya está en tu inbox** (lo descargaste por WhatsApp) o archivos de cualquier parte del disco? Esto define si priorizamos el explorador por ruta (b) o el upload clásico (a).
2. Cuando el archivo viene de fuera del inbox por upload (vía a), ¿quieres que la app intente borrar/mandar a papelera el original para no dejar duplicados, o solo avisar?
