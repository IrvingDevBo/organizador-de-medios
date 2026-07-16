# PRD — Organizador Personal de Medios

**Versión:** 1.0
**Fecha:** Julio 2026
**Autor:** Irving (con asistencia de Claude)
**Estado:** Listo para primera implementación

---

## 1. Resumen ejecutivo

Aplicación web de ejecución local (en la PC del usuario) para organizar contenido multimedia acumulado proveniente de redes sociales, recibido principalmente vía WhatsApp. La aplicación lee carpetas reales del sistema de archivos, permite revisar cada elemento (reproducir videos, ver imágenes, abrir links), asignarle una categoría y una calificación por estrellas, y al clasificarlo **mueve físicamente el archivo** desde una carpeta de entrada ("inbox") hacia carpetas de destino organizadas, registrando los metadatos en una base de datos local.

**Herramienta de construcción y ejecución:** Claude Code (local), por la necesidad de acceso real al sistema de archivos. Los artifacts de navegador quedan descartados por su sandbox.

---

## 2. Problema

El usuario acumula contenido guardado (videos, imágenes, links) que llega por WhatsApp sin ninguna estructura:

- Los archivos descargados se amontonan en una sola carpeta sin clasificar.
- Los links compartidos en chats quedan enterrados en el historial de conversaciones.
- No existe forma de buscar por tema ("recetas de cocina", "cosas del trabajo") ni de distinguir el contenido valioso del descartable.
- Revisar manualmente y mover archivos con el explorador es lento y propenso a abandono.

**Consecuencia:** el contenido guardado pierde su valor porque nunca se vuelve a encontrar.

---

## 3. Objetivos

### Objetivos del producto
1. Reducir a cero (o casi cero) el backlog de la carpeta inbox mediante un flujo de revisión rápido.
2. Que cada elemento clasificado sea recuperable por categoría y calificación en segundos.
3. Que la organización física en disco refleje la organización lógica (carpetas por categoría).

### No-objetivos (fuera de alcance de v1)
- Sincronización en la nube o acceso multi-dispositivo.
- Descarga automática de contenido desde WhatsApp o redes sociales.
- Edición de video/imagen.
- Múltiples usuarios o autenticación.
- Detección de duplicados (candidato para v2).
- Búsqueda por contenido (OCR, transcripción) — candidato para v2.

---

## 4. Usuario y contexto de uso

- **Usuario único:** Irving, en su PC personal (Windows).
- **Sesión típica:** abre la app, revisa un lote de elementos del inbox (5–30 elementos), clasifica cada uno, cierra la app.
- **Frecuencia esperada:** algunas veces por semana.

---

## 5. Tipos de contenido y su manejo

La aplicación distingue **tres tipos de contenido** con flujos distintos:

### 5.1 Videos descargados (archivos)
- Formatos mínimos: `.mp4`, `.webm`, `.mov`.
- Se reproducen dentro de la app (player HTML5 con controles: play/pausa, barra de progreso, volumen, pantalla completa).
- Al clasificar: el archivo se **mueve físicamente** a la carpeta de destino de su categoría.

### 5.2 Imágenes descargadas (archivos)
- Formatos mínimos: `.jpg`, `.jpeg`, `.png`, `.webp`, `.gif`.
- Se muestran en tamaño completo con posibilidad de zoom.
- Al clasificar: el archivo se **mueve físicamente** igual que los videos.

### 5.3 Links crudos de WhatsApp
- No son archivos: son URLs extraídas de chats (pegadas manualmente o importadas desde un export de chat `.txt`).
- Flujo de decisión propio: **"pendiente" o "clasificar ahora"**:
  - **Clasificar ahora:** el usuario abre el link en el navegador, decide categoría y estrellas, y el link queda registrado en la base de datos como clasificado.
  - **Pendiente:** el link queda en una cola de pendientes para revisarlo después, sin bloquear el flujo del resto del inbox.
- Los links no se "mueven" físicamente; su ciclo de vida vive solo en la base de datos.

---

## 6. Modelo de organización

### 6.1 Categorías
- Definidas por el usuario. Ejemplos iniciales: **Cocina, Trabajo, Cuidado del Hogar**.
- CRUD completo de categorías desde la app (crear, renombrar, eliminar).
- Cada categoría de archivos corresponde a **una carpeta física** en el directorio organizado (ej. `D:\Medios\Organizado\Cocina\`).
- Al renombrar una categoría, se renombra su carpeta; al eliminarla, se define qué pasa con su contenido (v1: no permitir eliminar categorías con contenido).

### 6.2 Calificación
- Escala de 1 a 5 estrellas, opcional al momento de clasificar.
- Editable después desde la biblioteca.

### 6.3 Arquitectura carpeta + base de datos (decisión ya tomada)
- **El disco es la fuente de verdad de los archivos:** la estructura de carpetas refleja las categorías.
- **La base de datos guarda los metadatos:** ruta actual, categoría, estrellas, tipo, fecha de clasificación, origen, y (para links) URL y estado pendiente/clasificado.
- Justificación: si la base de datos se pierde, los archivos siguen organizados en carpetas; si un archivo se mueve por fuera, la app puede detectar la inconsistencia (ver 8.4).

---

## 7. Flujos principales

### 7.1 Flujo de revisión del inbox (flujo central)
1. La app escanea la carpeta inbox configurada y lista todos los elementos sin clasificar.
2. El usuario abre el primer elemento: se reproduce el video / se muestra la imagen / se presenta el link.
3. El usuario asigna categoría (obligatoria) y estrellas (opcional).
4. Al confirmar:
   - **Archivo:** se mueve a `{carpeta_organizada}/{categoría}/` y se registra en la BD.
   - **Link:** se registra en la BD como clasificado.
5. La app avanza automáticamente al siguiente elemento.
6. Acciones alternativas por elemento: **saltar** (dejar en inbox), **eliminar** (a papelera del sistema, no borrado permanente), y para links, **dejar pendiente**.

### 7.2 Flujo de ingreso de links
1. El usuario pega una o varias URLs, o importa un archivo `.txt` de export de chat de WhatsApp.
2. La app extrae las URLs (regex sobre el texto) y las agrega a la cola de links del inbox.
3. Cada link entra al flujo de decisión pendiente / clasificar ahora.

### 7.3 Flujo de biblioteca (consulta)
1. Vista de todo el contenido ya clasificado.
2. Filtros: por categoría, por estrellas, por tipo (video/imagen/link), y búsqueda por nombre de archivo o URL.
3. Desde la biblioteca se puede: reproducir/ver el elemento, reclasificar (mueve el archivo a la nueva carpeta), cambiar estrellas, abrir la ubicación del archivo en el explorador.

---

## 8. Requisitos funcionales

| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-01 | Configurar ruta de carpeta inbox y ruta raíz de carpetas organizadas | Must |
| RF-02 | Escanear inbox y listar archivos de video e imagen soportados | Must |
| RF-03 | Reproducir video dentro de la app | Must |
| RF-04 | Mostrar imágenes dentro de la app | Must |
| RF-05 | Asignar categoría y estrellas a un elemento | Must |
| RF-06 | Mover físicamente el archivo a la carpeta de su categoría al clasificar | Must |
| RF-07 | Registrar metadatos en base de datos local | Must |
| RF-08 | CRUD de categorías (con creación de carpeta física) | Must |
| RF-09 | Ingreso de links (pegado manual y/o import de .txt) | Must |
| RF-10 | Flujo pendiente / clasificar ahora para links | Must |
| RF-11 | Vista de biblioteca con filtros por categoría, estrellas y tipo | Must |
| RF-12 | Reclasificar un elemento (mover a otra categoría) | Should |
| RF-13 | Eliminar elemento (a papelera del sistema) | Should |
| RF-14 | Saltar elemento durante la revisión | Should |
| RF-15 | Abrir ubicación del archivo en el explorador del sistema | Could |
| RF-16 | Detección de inconsistencias (archivo en BD que ya no existe en disco) | Could |

### 8.4 Manejo de errores y casos borde
- **Colisión de nombres al mover:** si ya existe un archivo con el mismo nombre en destino, renombrar con sufijo incremental (`archivo (2).mp4`). Nunca sobrescribir.
- **Archivo en uso / bloqueado:** mostrar error claro y dejar el elemento en el inbox.
- **Movimiento atómico:** primero mover el archivo, solo si tiene éxito escribir en la BD. Si la escritura en BD falla, revertir el movimiento (o al menos reportarlo).
- **Archivo desaparecido:** si el usuario borró algo por fuera, la app lo marca como "faltante" en lugar de fallar.
- **Formatos no soportados:** se listan pero se marcan como "no previsualizables"; aun así se pueden clasificar y mover.

---

## 9. Requisitos no funcionales

- **Local-first:** todo corre en la PC del usuario; sin dependencias de servicios externos para operar.
- **Rendimiento:** escanear un inbox de hasta ~2,000 archivos en menos de 5 segundos; la interfaz debe permanecer fluida durante el escaneo (carga progresiva).
- **Seguridad de datos:** ninguna operación destruye archivos de forma permanente (eliminar = papelera del sistema).
- **Portabilidad de la BD:** un solo archivo de base de datos, fácil de respaldar copiándolo.
- **Simplicidad de arranque:** un solo comando para levantar la app (ej. `npm start` o script equivalente) y se abre en el navegador local.

---

## 10. Arquitectura técnica propuesta

> Decisión de fondo ya tomada: aplicación web local con acceso real al filesystem, construida y ejecutada con Claude Code. Los detalles de stack quedan abiertos a ajuste durante la implementación.

- **Backend local:** servidor ligero (ej. Node.js/Express, o alternativamente ASP.NET Core si se prefiere alinear con el stack .NET de interés) que expone una API para: escanear carpetas, servir archivos multimedia (streaming de video con soporte de range requests), mover archivos, y CRUD de metadatos.
- **Frontend:** SPA servida por el mismo backend, accesible en `http://localhost:{puerto}`.
- **Base de datos:** **SQLite** (un archivo local, cero configuración, respaldo trivial).
- **Estructura de carpetas sugerida:**

```
D:\Medios\
├── Inbox\                  ← todo lo nuevo cae aquí
└── Organizado\
    ├── Cocina\
    ├── Trabajo\
    └── Cuidado del Hogar\
```

### 10.1 Esquema de datos (borrador)

```
items
- id            INTEGER PK
- tipo          TEXT      -- 'video' | 'imagen' | 'link'
- nombre        TEXT      -- nombre de archivo o título del link
- ruta_actual   TEXT NULL -- solo archivos
- url           TEXT NULL -- solo links
- categoria_id  INTEGER FK NULL
- estrellas     INTEGER NULL  -- 1..5
- estado        TEXT      -- 'inbox' | 'pendiente' | 'clasificado' | 'faltante'
- fecha_ingreso        DATETIME
- fecha_clasificacion  DATETIME NULL

categorias
- id      INTEGER PK
- nombre  TEXT UNIQUE
- carpeta TEXT           -- ruta física de la categoría
```

---

## 11. Criterios de aceptación de la v1

La v1 se considera completa cuando:

1. Puedo configurar mi carpeta inbox y mi carpeta organizada.
2. Puedo revisar un video del inbox, verlo dentro de la app, asignarle "Cocina" y 4 estrellas, y verificar que el archivo apareció en `Organizado\Cocina\` y desapareció del inbox.
3. Puedo hacer lo mismo con una imagen.
4. Puedo pegar un link de WhatsApp, marcarlo como pendiente, y luego encontrarlo en la cola de pendientes y clasificarlo.
5. Puedo abrir la biblioteca, filtrar por "Cocina" + 4 estrellas o más, y encontrar el video del punto 2.
6. Si intento clasificar un archivo cuyo nombre ya existe en destino, no se pierde ni se sobrescribe nada.

---

## 12. Fases sugeridas de implementación

| Fase | Alcance | Resultado verificable |
|------|---------|----------------------|
| 1 | Backend mínimo: escaneo de inbox + servir/mover archivos + SQLite | API funcional probada con curl |
| 2 | UI de revisión: player de video, visor de imágenes, asignación de categoría/estrellas | Flujo central completo para archivos |
| 3 | Links: ingreso, cola pendiente/clasificar ahora | Los 3 tipos de contenido cubiertos |
| 4 | Biblioteca con filtros + reclasificación | Criterios de aceptación 5 y 6 |
| 5 | Pulido: manejo de errores, casos borde, detección de faltantes | v1 completa |

---

## 13. Preguntas abiertas

1. ¿Stack del backend: Node.js (más simple para Claude Code) o ASP.NET Core (alineado con tu interés en .NET)?
2. ¿Las rutas de inbox/organizado se configuran desde la UI o en un archivo de configuración?
3. ¿Se quiere permitir **múltiples categorías por elemento** (tags) o una sola categoría? La estructura de carpetas físicas sugiere una sola; los tags serían solo lógicos en BD.
4. Para el import de chats de WhatsApp: ¿se usará el export oficial `.txt` de WhatsApp, o solo pegado manual de URLs en v1?
