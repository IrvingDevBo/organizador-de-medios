# PRD — Feature: Escaneo recursivo del inbox y papelera propia ("Para eliminar")

**Proyecto:** Organizador Personal de Medios
**Versión del feature:** 1.0 (v1.4 del producto)
**Estado:** Propuesto (planeado, pendiente de implementar)
**Depende de:** Escaneo del inbox (RF-02) y eliminación a papelera (RF-13) del PRD principal

> Este PRD cubre **dos capacidades** relacionadas con el ciclo de vida de los archivos del inbox:
> - **Parte A — Escaneo recursivo:** leer los videos/imágenes aunque estén dentro de subcarpetas, a cualquier nivel.
> - **Parte B — Papelera propia:** al eliminar, mover el archivo a una carpeta dedicada "Para eliminar" que el usuario vacía manualmente, en lugar de la Papelera de Windows.

---

## 1. Resumen

Hoy el inbox se escanea **solo en su primer nivel** y "Eliminar" manda el archivo a la **Papelera de Windows**. Este feature: (A) escanea el inbox **recursivamente** para encontrar archivos anidados en subcarpetas a cualquier profundidad, limpiando las subcarpetas que queden vacías al clasificar; y (B) cambia la estrategia de borrado a una **carpeta "Para eliminar"** gestionada por la app, dándole al usuario un paso de revisión propio antes del borrado definitivo, que hace manualmente.

---

## 2. Problema

- **Anidamiento:** el contenido que llega por WhatsApp/descargas a veces cae dentro de subcarpetas (por fecha, por chat, por descompresión de un .zip). Hoy esos archivos son **invisibles** para la app: quedan sin clasificar y sin que el usuario se entere.
- **Borrado:** la Papelera de Windows funciona, pero mezcla los descartes del organizador con todo lo demás del sistema, se vacía sola y no da un lugar claro para "revisar antes de borrar en serio". El usuario prefiere una **cola de descarte propia** que él controle.

---

## 3. Objetivos

1. Que ningún archivo soportado quede sin verse por estar dentro de subcarpetas.
2. Mantener el inbox ordenado: no dejar subcarpetas vacías tras clasificar.
3. Dar una papelera propia, revisable, para el borrado — sin borrar nunca de forma automática/permanente.

### No-objetivos
- Recrear la estructura de subcarpetas del inbox dentro de la carpeta organizada (el destino sigue siendo `{organizado}/{categoría}/`, plano).
- Vaciado automático de la carpeta "Para eliminar" (el borrado definitivo lo hace el usuario).
- Deduplicación de archivos por contenido (feature aparte).

---

## PARTE A — Escaneo recursivo del inbox

### 4.A Experiencia de usuario
- Al escanear el inbox, la app recorre **todos los niveles de subcarpetas** y lista los archivos soportados encontrados, sin importar su profundidad.
- Cada elemento sigue mostrándose igual; internamente se recuerda su ruta completa (anidada).
- Al **clasificar** un archivo anidado, se mueve a `{organizado}/{categoría}/` (igual que hoy, destino plano) y, si su subcarpeta de origen **quedó vacía**, esa subcarpeta se elimina. La limpieza sube por el árbol borrando carpetas que hayan quedado vacías, **sin pasar nunca la raíz del inbox** y **sin borrar jamás una carpeta con contenido**.

### 5.A Requisitos funcionales (Parte A)
| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-REC01 | Escanear el inbox recursivamente (todos los niveles de subcarpetas) | Must |
| RF-REC02 | Registrar y operar cada archivo por su ruta completa anidada | Must |
| RF-REC03 | Al clasificar/mover, borrar la subcarpeta de origen si quedó vacía (subiendo por el árbol hasta la raíz del inbox) | Must |
| RF-REC04 | No borrar nunca subcarpetas con contenido, ni la raíz del inbox | Must |
| RF-REC05 | Excluir del escaneo la carpeta organizada y la de "Para eliminar" si estuvieran dentro del inbox | Should |

---

## PARTE B — Papelera propia ("Para eliminar")

### 4.B Experiencia de usuario
- Al **eliminar** un archivo (video/imagen), en vez de mandarlo a la Papelera de Windows, se **mueve a la carpeta "Para eliminar"** de la app (por defecto `{organizado}/_Para eliminar/`, configurable).
- La confirmación lo deja claro: *"¿Mover 'archivo.mp4' a la carpeta Para eliminar? Podrás borrarlo definitivamente tú mismo."*
- En la app hay un acceso a esa carpeta: botón **"Abrir carpeta Para eliminar"** (la abre en el Explorador de Windows) para que el usuario borre a mano cuando quiera.
- **Links:** no tienen archivo; "Eliminar" sigue borrando solo el registro de la BD (sin carpeta).
- Colisión de nombres en la carpeta "Para eliminar": mismo sufijo incremental `archivo (2).mp4`, nunca sobrescribir.
- **Opcional (Should):** botón **"Vaciar Para eliminar"** que manda todo el contenido de esa carpeta a la Papelera de Windows de una vez (red de seguridad: sigue sin ser borrado permanente), con confirmación.

### 5.B Requisitos funcionales (Parte B)
| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-DEL01 | Al eliminar un archivo, moverlo a la carpeta "Para eliminar" en vez de a la Papelera de Windows | Must |
| RF-DEL02 | Ruta de la carpeta "Para eliminar" configurable, con default `{organizado}/_Para eliminar/` | Should |
| RF-DEL03 | Crear la carpeta si no existe; colisión de nombres con sufijo incremental | Must |
| RF-DEL04 | Botón "Abrir carpeta Para eliminar" en el Explorador | Must |
| RF-DEL05 | Eliminar link = solo borrar el registro (sin archivo) | Must |
| RF-DEL06 | Botón "Vaciar Para eliminar" → envía su contenido a la Papelera de Windows | Should |
| RF-DEL07 | Confirmaciones claras antes de mover a "Para eliminar" y antes de vaciar | Must |

---

## 6. Consideraciones técnicas

- **Parte A:** `FileSystemService.ListarArchivos` pasa de `SearchOption.TopDirectoryOnly` a `AllDirectories`. La sincronización disco↔BD y la detección de "faltante" (RF-16) siguen funcionando porque comparan rutas completas.
- **Exclusión (RF-REC05):** para evitar re-escanear lo ya organizado, el escaneo salta cualquier ruta que esté bajo la carpeta organizada o bajo la de "Para eliminar". Recomendación: que el inbox y el organizado sean árboles separados (idealmente validarlo en Configuración: el organizado no debe estar dentro del inbox).
- **Limpieza de vacías (RF-REC03):** tras `File.Move`, subir desde el directorio padre del archivo y borrar mientras la carpeta esté vacía y no sea la raíz del inbox. Nuevo método en `IFileSystemService` (ej. `LimpiarCarpetasVaciasHacia(dirDeArchivo, raizInbox)`).
- **Parte B — esquema:** agregar `RutaParaEliminar TEXT NULL` a la entidad `Configuracion` (migración EF Core). Si es null, se deriva de `{organizado}/_Para eliminar/`.
- **Parte B — servicio:** `MediaItemService.EliminarAsync` deja de llamar `EnviarAPapelera` para archivos y usa `MoverArchivo(ruta, carpetaParaEliminar)`. `EnviarAPapelera` (Microsoft.VisualBasic) se conserva para el "Vaciar" opcional (RF-DEL06).
- **Rendimiento:** el requisito de escanear ~2.000 archivos en <5 s se mantiene; `EnumerateFiles(AllDirectories)` es perezoso y no carga todo en memoria.
- **Compatibilidad:** los datos y flujos existentes no cambian; es aditivo. La documentación se actualiza de forma aditiva (README "Novedades v1.4", CONCEPTOS, ARQUITECTURA, COMANDOS).

---

## 7. Criterios de aceptación

1. Dejo un `.mp4` dentro de `Inbox\chat123\2024\` y al escanear aparece en la lista para clasificar.
2. Lo clasifico en *Cocina*: el archivo queda en `Organizado\Cocina\`, y las carpetas `2024\` y `chat123\` se borran por haber quedado vacías (pero si `chat123\` tuviera otro archivo, no se borra).
3. La raíz del inbox nunca se borra, aunque quede vacía.
4. Elimino un video: se mueve a `Organizado\_Para eliminar\`, no a la Papelera de Windows, y sigue ahí hasta que yo lo borre.
5. Pulso "Abrir carpeta Para eliminar" y se abre en el Explorador; borro los archivos a mano.
6. (Should) Pulso "Vaciar Para eliminar" y su contenido va a la Papelera de Windows.
7. Elimino un link: desaparece de la app sin crear ningún archivo.

---

## 8. Preguntas abiertas

1. ¿La carpeta "Para eliminar" debe estar dentro del organizado (default propuesto) o en una ruta aparte que configures?
2. Además de mover a "Para eliminar", ¿quieres conservar el botón "Vaciar → Papelera de Windows" como red de seguridad (propuesto como Should), o el vaciado lo harás siempre tú en el Explorador?
3. ¿Límite de profundidad en el escaneo? Propuesta: sin límite (todos los niveles).

---

## 9. Decisiones ya tomadas (consultadas)

- **Estrategia de borrado:** carpeta "Para eliminar" propia de la app (no la Papelera de Windows) — el usuario vacía manualmente.
- **Subcarpetas vacías:** se borran tras clasificar, solo si quedaron vacías (nunca con contenido, nunca la raíz).
