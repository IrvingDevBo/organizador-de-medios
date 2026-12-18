# 📁 Organizador Personal de Medios — Guía técnica

> 🇬🇧 English version: [GUIA-TECNICA.en.md](GUIA-TECNICA.en.md) · 🏠 Presentación del proyecto: [README.md](README.md) · 📸 Estado actual del sistema: [ESTADO-DEL-SISTEMA.md](ESTADO-DEL-SISTEMA.md)
>
> Este documento era el README hasta diciembre de 2026, cuando el README pasó a ser la presentación de portafolio. Aquí sigue todo lo técnico: instalar, levantar, usar, la API y las novedades de cada versión.

Aplicación web **local** para organizar videos, imágenes y links acumulados de WhatsApp: revisas tu carpeta *inbox*, asignas categoría y estrellas, y la app **mueve físicamente** cada archivo a su carpeta de categoría, registrando los metadatos en una base SQLite.

> **🆕 v1.1 (julio 2026):** descripciones con **dictado por voz** y **#hashtags** que se vuelven etiquetas filtrables, **búsqueda ampliada** en la biblioteca (texto + etiquetas, en vivo y sin acentos) y **convertir un link en video** adjuntando el archivo descargado. Ver la sección [Novedades v1.1](#novedades-v11) y los PRDs en `docs/prd/`.
>
> **🆕 v1.2 (julio 2026):** **deduplicación de links** (los repetidos se descartan solos, con URL normalizada y botón de limpieza) y **descarga directa**: la app descarga el video del link con yt-dlp y lo guarda ya clasificado, en un clic. Ver [Novedades v1.2](#novedades-v12).
>
> **🆕 v1.3 (julio 2026):** **fecha de publicación de los links** — la app obtiene con yt-dlp cuándo se publicó originalmente el contenido, por link o en lote para poner al día el inbox. Ver [Novedades v1.3](#novedades-v13).
>
> **🆕 v1.4 (julio 2026):** **escaneo recursivo del inbox** (los videos se encuentran aunque estén en subcarpetas, a cualquier nivel) y **papelera propia**: al eliminar, el archivo va a una carpeta "Para eliminar" que tú vacías manualmente. Ver [Novedades v1.4](#novedades-v14).
>
> **🆕 v1.5 (julio 2026):** **espacios de trabajo** — varias bibliotecas independientes (cada una con su BD, sus carpetas y su usuario). En el login eliges el espacio ANTES de las credenciales, y puedes crear/cambiar/renombrar espacios desde la propia app, sin reiniciar nada. Ver [Novedades v1.5](#novedades-v15).
>
> **🔧 v1.6 (julio 2026):** **fix de rendimiento** — escribir en el campo de descripción se sentía lento con inboxes grandes (~2.000 items). Ver [Novedades v1.6](#novedades-v16--fix-de-rendimiento).
>
> **🔧 v1.7 (julio 2026):** **fix del auto-bloqueo** — clasificar un video mientras se reproducía fallaba con "archivo en uso": el bloqueado era el propio streaming de la app. Ver [Novedades v1.7](#novedades-v17--fix-clasificar-mientras-el-video-se-reproduce).
>
> **🆕 v1.8 (julio 2026):** **categorías como botones-icono** (emoji + nombre) y **clasificación rápida** — con el toggle activo, tocar una categoría clasifica un video al instante. Ver [Novedades v1.8](#novedades-v18--categor%C3%ADas-icono-y-clasificaci%C3%B3n-r%C3%A1pida).
>
> **🔤 v1.10 (julio 2026):** **renombrado ES → EN** — el código, el esquema de la base y el contrato HTTP pasan a inglés; los comentarios y la interfaz siguen en español. Sin features nuevas. **Tendrás que iniciar sesión otra vez.** Ver [Novedades v1.10](#novedades-v110--renombrado-es--en).

- **Backend:** .NET 8 (ASP.NET Core Web API) · Clean Architecture · EF Core + SQLite · JWT · Swagger
- **Frontend:** React 19 + Vite + TypeScript · arquitectura por features · axios · Context API · **Mantine** (UI)

---

## 1. Requisitos previos

| Herramienta | Versión mínima | Verificar con |
|---|---|---|
| SDK de .NET | 8.0 (funciona con el SDK 10 instalado) | `dotnet --version` |
| Node.js | 18+ | `node --version` |
| npm | 9+ | `npm --version` |
| Windows | 10/11 (la papelera y el explorador usan APIs de Windows) | — |

> **Nota sobre .NET:** el proyecto targetea `net8.0`, pero incluye `<RollForward>LatestMajor</RollForward>`, así que corre sin problemas sobre el runtime de .NET 10 (que es lo que hay instalado en esta máquina). No hay que instalar nada adicional.

---

## 2. Instalación

```powershell
# 1. Backend: restaurar paquetes NuGet
cd D:\Organizador\backend
dotnet restore

# 2. Frontend: instalar dependencias npm
cd D:\Organizador\frontend
npm install
```

**3. Clave JWT propia (una sola vez).** La clave de `appsettings.json` es un valor de ejemplo, porque el repositorio es público: con ella cualquiera podría firmar tokens válidos. La real se guarda con *user secrets*, fuera del repo, en tu perfil de Windows, y en modo Development reemplaza a la de ejemplo:

```powershell
cd D:\Organizador\backend\MediaOrganizer.API
dotnet user-secrets set "Jwt:Key" "<una clave aleatoria de 32+ caracteres>"
```

Si no lo haces, la app arranca igual pero avisa en el log (`Jwt:Key usa el valor de ejemplo`). Cambiar la clave invalida las sesiones abiertas: toca volver a iniciar sesión.

**4. Motor de descargas (opcional).** La descarga directa, la fecha de publicación y la previsualización de links usan **yt-dlp** y **ffmpeg**, que no vienen en el repositorio. Ponlos en la carpeta `tools\`, en la raíz del proyecto:

```powershell
cd D:\Organizador
New-Item -ItemType Directory -Force tools
Invoke-WebRequest "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe" -OutFile "tools\yt-dlp.exe"
# ffmpeg.exe y ffprobe.exe: descarga el build "essentials" de https://www.gyan.dev/ffmpeg/builds/
# y copia los dos .exe de su carpeta bin\ a tools\
```

Sin ellos, todo lo demás funciona; esos botones quedan deshabilitados con el motivo.

**5. Tests.** Los tests unitarios (xUnit) cubren la política pura: normalización de URLs, hashtags, búsqueda sin acentos, clasificación de errores de yt-dlp, previsualización y validación de nombres de categoría.

```powershell
dotnet test D:\Organizador\backend\MediaOrganizer.slnx
```

---

## 3. Base de datos (EF Core Code First + migraciones)

La base es **un solo archivo** (`organizador.db`) que se crea en `backend\MediaOrganizer.API\`. Respaldarla = copiar ese archivo.

**No necesitas hacer nada:** al arrancar, la API ejecuta `db.Database.Migrate()` y aplica las migraciones pendientes automáticamente (crea el archivo y las tablas la primera vez).

Si prefieres hacerlo manualmente, o crear nuevas migraciones tras cambiar entidades:

```powershell
cd D:\Organizador\backend

# La máquina tiene runtime .NET 10; esta variable deja correr la herramienta EF de .NET 8:
$env:DOTNET_ROLL_FORWARD = 'LatestMajor'

# Aplicar migraciones a la base:
dotnet ef database update --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API

# Crear una migración nueva (después de modificar entidades):
dotnet ef migrations add NombreDeLaMigracion --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
```

> `dotnet-ef` ya está instalado como herramienta local (ver `backend/dotnet-tools.json`). Si clonas el proyecto en otra máquina: `dotnet tool restore`.

---

## 4. Levantar la aplicación

Necesitas **dos terminales** (backend y frontend):

**Terminal 1 — Backend (puerto 5058):**
```powershell
cd D:\Organizador\backend\MediaOrganizer.API
dotnet run
```
Espera a ver `Now listening on: http://localhost:5058`.

**Terminal 2 — Frontend (puerto 5173):**
```powershell
cd D:\Organizador\frontend
npm run dev
```

Abre **http://localhost:5173** en el navegador.

- Swagger (probar la API directamente): **http://localhost:5058/swagger**

---

## 5. Primer uso, paso a paso

1. **Regístrate** en http://localhost:5173/register (email + contraseña de 8+ caracteres). Quedas logueado automáticamente.
2. Ve a **Configuración** y define tus rutas, por ejemplo:
   - Inbox: `D:\Medios\Inbox`
   - Organizada: `D:\Medios\Organizado`
   (si las carpetas no existen, la app las crea).
3. Ve a **Categorías** y crea las tuyas (ej. *Cocina*, *Trabajo*, *Cuidado del Hogar*). Cada una crea su carpeta física en `D:\Medios\Organizado\<Categoría>\`.
4. Copia videos/imágenes a tu carpeta inbox y entra a **Inbox**: la app los escanea (incluidas **todas las subcarpetas**, v1.4) y te los muestra uno por uno. Asigna categoría (+ estrellas opcionales) y pulsa **Clasificar y mover** — el archivo se mueve físicamente a la carpeta de la categoría. También puedes **Saltar** o **Eliminar** (desde v1.4 va a la carpeta **"Para eliminar"**, que tú vacías cuando quieras; nunca hay borrado permanente automático).
5. En **Links** pega URLs (o importa el export `.txt` de un chat de WhatsApp): los links extraídos entran al inbox. Desde el inbox puedes clasificarlos o dejarlos **Pendientes**; la cola de pendientes vive en la página Links.
6. En **Biblioteca** filtra por categoría, estrellas mínimas, tipo o texto; y desde ahí puedes ver el contenido, cambiar estrellas, **reclasificar** (mueve el archivo a la nueva carpeta), abrir la ubicación en el Explorador (📂) o eliminar.

---

## 6. Probar la API con Swagger y JWT

1. Abre http://localhost:5058/swagger.
2. Ejecuta `POST /api/auth/register` (o `/login` si ya tienes usuario) con:
   ```json
   { "email": "tu@email.com", "password": "unaClaveSegura" }
   ```
3. Copia el valor de `token` de la respuesta (sin comillas).
4. Pulsa el botón **Authorize** 🔓 (arriba a la derecha), pega el token y confirma. *No* escribas la palabra "Bearer": se antepone sola.
5. Ya puedes probar cualquier endpoint protegido. Sin token responden **401**.

Con `curl`:
```bash
TOKEN=$(curl -s -X POST http://localhost:5058/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"tu@email.com","password":"unaClaveSegura"}' | sed -E 's/.*"token":"([^"]+)".*/\1/')

curl -H "Authorization: Bearer $TOKEN" http://localhost:5058/api/inbox
```

### Endpoints principales

> 🔤 **Las rutas están en inglés desde v1.10.** Si vienes de una versión anterior,
> la tabla de equivalencias está en [Novedades v1.10](#novedades-v110--renombrado-es--en).

| Método y ruta | Qué hace |
|---|---|
| `POST /api/auth/register` · `POST /api/auth/login` | Obtener token JWT (públicos) |
| `GET/PUT /api/settings` | Rutas de inbox y carpeta organizada |
| `GET/POST /api/categories` · `PUT/DELETE /api/categories/{id}` | CRUD de categorías (con carpeta física) |
| `GET /api/inbox` | Escanear inbox y sincronizar con la BD |
| `POST /api/items/{id}/classify` | Clasificar/reclasificar (mueve el archivo) |
| `POST /api/items/{id}/pending` | Dejar un link pendiente |
| `PUT /api/items/{id}/stars` | Cambiar calificación |
| `DELETE /api/items/{id}` | Eliminar (archivo → carpeta "Para eliminar", v1.4) |
| `POST /api/items/{id}/open-location` | Abrir el Explorador con el archivo |
| `POST /api/links` · `GET /api/links/pending` | Ingresar links / cola de pendientes |
| `GET /api/library?categoryId&minStars&type&q` | Búsqueda con filtros — v1.1: `q` acepta términos AND y `#etiquetas` |
| `GET /api/media/{id}?access_token=...` | Streaming de video/imagen (range requests) |
| `GET /api/tags` | Etiquetas existentes con conteo de uso (v1.1) |
| `PUT /api/items/{id}/description` | Editar descripción; re-sincroniza etiquetas (v1.1) |
| `POST /api/items/{id}/convert-to-video` | Convierte un link en video: multipart (`file`, `categoryId`, `stars`, `description`) (v1.1) |
| `GET /api/links/duplicates` · `POST /api/links/remove-duplicates` | Conteo y limpieza de links duplicados (v1.2) |
| `GET /api/downloads/engine` | ¿Está disponible yt-dlp + ffmpeg? (v1.2) |
| `POST /api/downloads` · `GET /api/downloads/current` · `POST /api/downloads/cancel` | Descarga directa: iniciar / progreso por polling / cancelar (v1.2) |
| `POST /api/items/{id}/published-date` | Obtiene la fecha de publicación de un link (v1.3) |
| `POST /api/dates/update` · `GET /api/dates/current` · `POST /api/dates/cancel` | Lote de fechas: iniciar / progreso / cancelar (v1.3) |
| `GET /api/trash` · `POST /api/trash/open` · `POST /api/trash/empty` | Carpeta "Para eliminar": info / abrir en Explorador / vaciar (v1.4) |
| `GET /api/workspaces` · `POST /api/workspaces` · `POST /api/workspaces/activate` · `PUT/DELETE /api/workspaces/{name}` | Espacios de trabajo: listar / crear / activar / renombrar / quitar — anónimos, el login los usa antes de autenticar (v1.5) |

**Valores del JSON** (v1.10): `type` es `video|image|link|file` y `status` es
`inbox|pending|classified|missing`.

---

## 7. Estructura de carpetas

```
D:\Organizador\
├── backend\
│   ├── MediaOrganizer.slnx              ← solución .NET
│   ├── dotnet-tools.json                ← herramienta local dotnet-ef
│   ├── MediaOrganizer.Domain\           ← CAPA 1: núcleo (sin dependencias)
│   │   ├── Entities\                    ←   User, Category, MediaItem, Settings, Tag, ItemTag…
│   │   ├── Enums\                       ←   ItemType, ItemStatus
│   │   ├── Common\                      ←   TextNormalizer, UrlNormalizer (funciones puras)
│   │   └── Interfaces\                  ←   IRepository<T>, repos específicos, IUnitOfWork
│   ├── MediaOrganizer.Application\      ← CAPA 2: casos de uso
│   │   ├── Common\                      ←   excepciones, JwtSettings, formatos soportados
│   │   ├── DTOs\                        ←   objetos de entrada/salida de la API
│   │   ├── Interfaces\                  ←   IFileSystemService, IJwtTokenGenerator, IPasswordHasher…
│   │   ├── Mapping\                     ←   mapeo entidad→DTO (métodos de extensión)
│   │   ├── Services\                    ←   Auth, Inbox, Category, MediaItem, Link, Library, Settings…
│   │   ├── Validators\                  ←   reglas FluentValidation
│   │   └── DependencyInjection.cs       ←   registro DI de la capa
│   ├── MediaOrganizer.Infrastructure\   ← CAPA 3: implementaciones concretas
│   │   ├── Persistence\                 ←   AppDbContext (EF Core), repositorios, UnitOfWork
│   │   ├── Migrations\                  ←   migraciones Code First
│   │   ├── Services\                    ←   FileSystemService (disco/papelera), JWT, PBKDF2, yt-dlp
│   │   └── DependencyInjection.cs
│   └── MediaOrganizer.API\              ← CAPA 4: HTTP
│       ├── Controllers\                 ←   Auth, Settings, Categories, Inbox, Items, Links, Library, Media…
│       ├── Middleware\                  ←   ExceptionHandlingMiddleware (errores globales)
│       ├── Program.cs                   ←   composition root: DI + JWT + Swagger + pipeline
│       ├── appsettings.json             ←   conexión SQLite, clave JWT, CORS, Downloads
│       ├── espacios.json                ←   (no versionado) registro de espacios de trabajo
│       └── organizador.db               ←   (no versionado) LA base de datos
├── frontend\
│   └── src\
│       ├── main.tsx                     ← entry point (MantineProvider + Router + AuthProvider)
│       ├── theme.ts                     ← tema de Mantine (color, radios, fuente)
│       ├── App.tsx                      ← definición de rutas (públicas y protegidas)
│       ├── types.ts                     ← tipos espejo de los DTOs del backend
│       ├── lib\                         ← apiClient (axios + interceptores JWT) y APIs compartidas
│       ├── components\                  ← compartidos: Layout, StarRating, MediaPreview, DescriptionInput
│       └── features\                    ← ARQUITECTURA POR FEATURES
│           ├── auth\                    ←   AuthContext, useAuth, ProtectedRoute, Login/Register
│           ├── settings\                ←   página + servicio
│           ├── categories\              ←   página + servicio + useCategories
│           ├── inbox\                   ←   página + servicio + useInbox (flujo de revisión)
│           ├── links\                   ←   ingreso + import .txt + cola de pendientes
│           └── library\                 ←   página + servicio + useLibrary (filtros)
├── README.md                            ← este archivo
├── ESTADO-DEL-SISTEMA.md                ← el snapshot: qué existe hoy (se reescribe cada fase)
├── CONCEPTOS.md                         ← guía de todos los conceptos y patrones usados
├── ARQUITECTURA.md                      ← diagramas (Mermaid) y responsabilidades
├── COMANDOS.md                          ← todos los comandos + bugs instructivos
└── INVENTARIO-DOCUMENTOS.md             ← qué documento sirve para qué
```

> Los nombres de carpeta del frontend están en inglés desde v1.10; el backend ya
> lo estaba. Ver [Novedades v1.10](#novedades-v110--renombrado-es--en).

Cada *feature* del frontend agrupa **sus** componentes, hooks, servicios y tipos: para entender o modificar "links", todo está en `features/links/`.

---

## Novedades v1.1

> Esta sección documenta los tres features agregados en julio 2026 sobre la v1.0 (los PRDs completos están en `docs/prd/`). **Qué cambió y por qué:** la v1.0 solo permitía buscar por nombre/URL y los links clasificados quedaban frágiles (el contenido puede borrarse de la plataforma). La v1.1 agrega contexto (descripciones), estructura sin fricción (hashtags → etiquetas) y permanencia (guardar el video real de un link).

### 📝 Descripción con hashtags y dictado (PRD "Formato híbrido")

Al clasificar (inbox, links pendientes) y al editar desde la biblioteca (botón **✏ Descripción**):

- Escribe texto libre y agrega `#etiquetas` en cualquier parte: se **resaltan en vivo** y al guardar se convierten en etiquetas filtrables. El texto es la fuente de verdad: si editas y borras un `#tag`, la etiqueta se quita del elemento.
- Al teclear `#` aparece **autocompletado** con tus etiquetas existentes (evita crear `#receta` y `#recetas` por accidente).
- `#Rápido` y `#rapido` son la **misma etiqueta** (se normalizan sin mayúsculas ni acentos); se muestra la forma en que la escribiste la primera vez.
- **Dictado por voz** 🎤 (Chrome/Edge): pulsa el micrófono y habla; di *"hashtag receta"* (o *"etiqueta receta"*) y se convierte en `#receta`. ⚠️ Única función que requiere internet: el navegador procesa el audio en línea.

### 🔎 Búsqueda ampliada en la biblioteca (PRD "Búsqueda")

- Una barra de búsqueda principal que busca en **descripción, nombre de archivo y URL**, con resultados **en vivo** mientras escribes (debounce de 250 ms, sin botón "buscar").
- Sintaxis: `salteñas masa` = ambos términos (AND) · `#receta` = etiqueta exacta · `#receta horno` = etiqueta Y texto. Todo **insensible a acentos**: "saltenas" encuentra "salteñas".
- Combinable con los filtros existentes de categoría/estrellas/tipo; los **filtros activos** se muestran como chips con ✕ individual y "Limpiar todo".
- Las etiquetas de cada elemento son **chips clicables** (clic = se agrega a la búsqueda) y el botón **🏷 Etiquetas** abre el panel de más usadas con conteo.
- Los términos encontrados se **resaltan** en los resultados.

### 🎬 Convertir un link en video (PRD "Link a video")

El flujo pensado para tu caso real: ves el link en la app → descargas el video por tu cuenta → vuelves y pulsas **"Agregar video"** (disponible en el inbox y en la cola de pendientes):

1. Eliges el archivo descargado (selector del navegador, filtrado a video).
2. Lo **previsualizas al instante** (aún no se sube nada) con la URL original visible como "Origen". **"Quitar video"** vuelve a la vista de link sin efectos.
3. Al confirmar, el archivo se guarda en la carpeta de la categoría (mismas reglas de colisión: nunca sobrescribe) y el elemento **pasa de link a video**, conservando la URL como origen — visible y clicable en la biblioteca.
4. Si no agregas video, el flujo del link sigue exactamente igual que antes.

Notas: el archivo original queda donde lo descargaste (el navegador no permite moverlo; puedes borrarlo tú). Si cancelas en cualquier punto antes de confirmar, el link queda intacto.

### Cambios internos (v1.1)

- **Base de datos:** nueva migración `DescripcionEtiquetasYConversionLinks` (se aplica sola al arrancar): columnas `Descripcion`, `DescripcionNormalizada`, `NombreNormalizado`, `UrlOrigen` en items; tablas `Etiquetas` + `ItemEtiquetas` (N:M); y `CamposCategoria` + `ItemValoresCampo` (esquema anticipado de la fase 2 del PRD de formato, **sin UI todavía**, a propósito).
- **Sin librerías nuevas:** el dictado usa la Web Speech API nativa del navegador y la subida usa `FormData`/multipart estándar.
- Requisitos no implementados a propósito (prioridad Could/Won't de los PRDs): renombrar/fusionar etiquetas globalmente (RF-F08), detección de archivo ya clasificado al convertir (RF-L09), arrastrar-y-soltar (RF-L08, requeriría el paquete extra @mantine/dropzone), e imágenes como adjunto de link (RF-L10, Won't v1).

---

## Novedades v1.2

> Dos features nuevos sobre la v1.1 (PRDs en `docs/prd/`). **Qué cambió y por qué:** el mismo link llegaba varias veces por distintos chats (trabajo repetido en el inbox), y para guardar el video de un link había que descargarlo a mano con otra herramienta y volver a adjuntarlo — la v1.2 elimina ambas fricciones.

### 🧹 Eliminación de links duplicados (PRD "Links duplicados")

- **Al ingresar links** (pegado o import de .txt), la app **normaliza** cada URL y descarta las repetidas: dentro del mismo texto, contra tu inbox/pendientes, y contra lo ya clasificado — incluidos los videos convertidos cuyo origen fue ese link. El resumen te dice cuántos se omitieron y por qué, con lista expandible y salto directo a la biblioteca para los ya clasificados.
- **Qué cuenta como duplicado:** `HTTPS://WWW.Sitio.com/x/` = `https://sitio.com/x`, se ignoran parámetros de tracking (`utm_*`, `fbclid`, `igsh`…, los de contenido como `?v=` se conservan), y `youtu.be/ABC` = `youtube.com/watch?v=ABC`. Los acortadores (bit.ly) **no** se resuelven en v1 (requeriría red).
- **Botón "🧹 Eliminar duplicados"** en la página Links: limpia los duplicados preexistentes conservando **el más antiguo** de cada grupo, con confirmación previa y resumen. Si el duplicado eliminado tenía descripción o estrellas y el conservado no, los datos se **trasladan** (no se pierde nada). Decisión tomada: la limpieza corre **solo bajo demanda**, nunca automática.
- La unicidad también vive **en la base de datos** (columna `UrlNormalizada` con índice UNIQUE): aunque la lógica fallara, un duplicado no puede insertarse. Al primer arranque tras actualizar, un *backfill* automático calcula la URL normalizada de tus links existentes.

### ⬇ Descargar y guardar el video del link (PRD "Descarga directa")

El complemento automático de "Agregar video": ahora la app **descarga el video por ti** usando **yt-dlp** (el motor estándar que soporta cientos de plataformas).

1. En un link (inbox o pendientes), asigna **categoría** (obligatoria — el botón está deshabilitado sin ella), y opcionalmente estrellas/descripción.
2. Pulsa **"⬇ Descargar y guardar"**: verás el progreso ("Descargando… 43%") y puedes **cancelar** en cualquier momento.
3. Si la descarga tiene éxito, el guardado es automático: el video queda en la carpeta de la categoría, el elemento pasa a ser un **video** con la URL como origen, y hereda estrellas y descripción.
4. Si falla, **no se guarda nada**: verás "Este link no contiene un video" o "No fue posible descargar el video" (con el motivo: privado/eliminado, requiere login, la plataforma no lo permite, falló la conexión), tu clasificación sigue en pantalla, y puedes **Reintentar**, **Agregar el video manualmente** o clasificarlo como link normal.

**Honestidad del feature (del propio PRD):** algunas plataformas bloquean la descarga y la tasa de éxito varía con el tiempo — por eso el fallo tiene salidas claras hacia el flujo manual. Límites configurables en `appsettings.json` (sección `Descargas`): calidad máxima 1080p, tamaño máximo 500 MB, timeout sin progreso 60 s.

**El motor vive en `D:\Organizador\tools\`** (yt-dlp.exe, ffmpeg.exe, ffprobe.exe — decisión: dentro del proyecto, sin tocar tu sistema). Si yt-dlp empieza a fallar seguido, actualízalo descargando la última versión:

```powershell
Invoke-WebRequest "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe" -OutFile "D:\Organizador\tools\yt-dlp.exe"
```

Si falta algún ejecutable, la app lo avisa al arrancar y el botón queda deshabilitado con el motivo.

### Cambios internos (v1.2)

- Migración `UrlNormalizadaDuplicados` (se aplica sola al arrancar) + backfill idempotente de URLs normalizadas.
- Descargas: patrón **iniciar + polling** (una descarga a la vez), área temporal `descargas_tmp/` que se limpia al arrancar, y proceso yt-dlp cancelable con timeout de inactividad.
- No implementado a propósito (prioridades Could/Won't): lista de tracking configurable por UI (RF-DUP09), registro de intentos fallidos (RF-D10) y descarga en lote (RF-D11).

---

## Novedades v1.3

> Un feature sobre la v1.2 (PRD en `docs/prd/`). **Qué cambió y por qué:** la app solo conocía la *fecha de ingreso* (cuándo el link entró a la app), que no dice nada sobre qué tan viejo es el contenido. Ahora puede obtener la **fecha de publicación original** (cuándo se subió ese reel/video a su plataforma).

### 📅 Fecha de publicación de los links

- **Por link (bajo demanda):** botón **"📅 Obtener fecha"** en la cola de pendientes y un ícono 📅 en la biblioteca. La app consulta la fecha con **yt-dlp** (sin descargar el video) y, si el link no es un video, prueba las meta-tags de la página (Open Graph). La fecha se muestra junto al elemento ("📅 publicado 24 abr 2005"), distinta de la fecha de clasificación.
- **En lote (poner al día el inbox):** botón **"📅 Actualizar fechas"** en la página de Links. Recorre en segundo plano los links **que aún no se han consultado**, con una **pausa entre cada uno** para no provocar bloqueos de las plataformas, mostrando progreso ("Procesando 34 de 210…") y **cancelable**. Al terminar: "Listo: 180 con fecha, 22 sin fecha, 8 fallidos".
- **Sin reintentos ciegos:** un link cuya plataforma no da fecha se marca "consultado" y no se vuelve a intentar en el lote; los que **fallan por red** SÍ quedan para reintentar.

**Requiere internet** al consultar (como la descarga y el dictado) y reutiliza el mismo yt-dlp de `tools/` — sin dependencias nuevas. La cobertura es parcial: muchos reels dan su fecha vía yt-dlp, algunos artículos vía Open Graph, y otros simplemente no la exponen.

### Cambios internos (v1.3)

- Migración `FechaPublicacionLinks` (se aplica sola): columnas `FechaPublicacion` y `FechaPublicacionConsultada` en items.
- Puerto `IMetadataExtractor` (Application) + implementación yt-dlp `--dump-single-json` con respaldo Open Graph (Infrastructure). El lote reutiliza el patrón singleton + polling de la descarga, con throttle configurable (`Descargas:ThrottleFechasMs`, por defecto 1500 ms) y cancelación que mata el proceso yt-dlp en curso.
- No implementado a propósito (Could/Won't): guardar título/autor del contenido (RF-FP10, candidato inmediato a v2, el mismo JSON ya los trae) y captura oportunista durante la descarga (RF-FP09).

---

## Novedades v1.4

> Un PRD con dos capacidades sobre el ciclo de vida de los archivos (PRD en `docs/prd/`). **Qué cambió y por qué:** (A) el inbox solo se escaneaba en su primer nivel, así que un video dentro de una subcarpeta era invisible; (B) "Eliminar" mandaba a la Papelera de Windows, que mezcla los descartes con todo el sistema — ahora hay una cola de descarte propia que tú controlas.

### 📂 Escaneo recursivo del inbox

- El escaneo ahora recorre **todas las subcarpetas del inbox, a cualquier profundidad**: nada queda invisible por estar anidado (por chat, por fecha, por descomprimir un .zip).
- Al clasificar (o eliminar) un archivo anidado, si su subcarpeta de origen **quedó vacía se borra**, y sigue subiendo por el árbol borrando vacías — **nunca** una carpeta con contenido, **nunca** la raíz del inbox. El inbox se mantiene limpio solo.
- Salvaguarda de configuración: la carpeta organizada **no puede estar dentro del inbox** (el escaneo recursivo la re-leería); si lo intentas, la app lo rechaza con un mensaje claro. Igual con la carpeta "Para eliminar": se excluye del escaneo.

### 🗑 Papelera propia ("Para eliminar")

- **Eliminar un video/imagen ya no va a la Papelera de Windows:** se **mueve** a la carpeta "Para eliminar" (default `{organizado}\_Para eliminar\`, configurable en Configuración), con las mismas reglas anti-colisión de siempre. El archivo se queda ahí **hasta que tú lo borres** — la app nunca borra permanentemente.
- En **Configuración** hay una tarjeta "🗑 Para eliminar" con: cuántos archivos esperan borrado, **"Abrir en el Explorador"** (para borrarlos a mano) y **"Vaciar → Papelera de Windows"** (manda todo a la papelera del sistema de una vez, como red de seguridad — sigue siendo recuperable).
- Los **links** no tienen archivo: eliminarlos solo borra su registro, como siempre.

### Cambios internos (v1.4)

- Migración `RutaParaEliminar` (se aplica sola): columna nueva en la configuración.
- `ListarArchivos` pasa de `TopDirectoryOnly` a `AllDirectories`; nuevo `LimpiarCarpetasVacias(carpeta, raiz)` con doble seguro (verifica vacío + `Directory.Delete` sin recursive lanza si hay contenido); `EliminarAsync` usa `MoverArchivo` hacia la papelera propia. `EnviarAPapelera` (Microsoft.VisualBasic) se conserva para el botón "Vaciar".
- La limpieza de carpetas vacías corre **después** de confirmar la BD, para que un rollback (mover el archivo de vuelta) aún tenga su carpeta.

---

## Novedades v1.5

> PRD "Espacios de trabajo" (en `docs/prd/`). **Qué cambió y por qué:** querías usar los mismos features con **otros videos y otra data**. Antes la app tenía UNA biblioteca fijada en `appsettings.json`; ahora puedes tener varias, cada una completamente aislada, y elegirla al entrar.

### 🗂 Espacios de trabajo

**Un espacio = un archivo `.db` + sus carpetas (inbox/organizado/para-eliminar) + sus categorías, etiquetas y usuario.** Nada se comparte entre espacios salvo la app y `tools/`.

- **El flujo de entrada:** en el **login**, arriba de las credenciales, eliges el **espacio de trabajo** (o creas uno nuevo con el botón ＋ poniéndole solo el nombre). Elegirlo activa su BD al instante; después ingresas **las credenciales de ese espacio** y entras. El botón lo deja claro: "Entrar a *Trabajo*".
- **Espacio nuevo:** la app crea su BD sola (`espacios/<nombre>.db`, con todas las migraciones), te pide **registrarte** (cada espacio tiene su propio usuario) y configurar **sus** rutas — el flujo de primer arranque de siempre.
- **Dentro de la app:** el espacio activo está siempre visible en la barra superior (badge de color si no es "Personal") y en el título de la pestaña. Desde su menú puedes **cambiar de espacio** (te lleva al login del destino), **crear**, **renombrar** y **quitar de la lista** — quitar **nunca** borra el `.db` ni las carpetas.
- **Salvaguardas:** no se puede cambiar de espacio con una **descarga o lote de fechas en curso**; y si configuras una carpeta que **ya usa otro espacio**, la app te lo advierte nombrando al dueño, te sugiere crear otra (ej. `...\Inbox-Trabajo`) y solo continúa si lo confirmas (marcador `.organizador-espacio` dentro de cada carpeta).
- **Sesiones que no se cruzan:** el token JWT queda atado a su espacio (claim); el token de "Personal" no sirve en "Trabajo" — al cambiar, siempre pasas por el login del destino.

### Cambios internos (v1.5)

- **Conexión dinámica:** el `DbContext` ya no fija su conexión al arrancar; la resuelve **en cada petición** desde el registro `espacios.json` (administrado por la app, sembrado con "Personal" → tu BD actual en el primer arranque: **compatibilidad total**). Activar un espacio migra su BD y ejecuta los backfills idempotentes, como un arranque.
- **Sin migración EF:** el registro de espacios es estado de *aplicación* (JSON), no de negocio (BD) — no podría vivir en la BD porque es quien decide QUÉ BD usar.
- Al cambiar de espacio se liberan los pools de conexiones SQLite (para poder borrar a mano el `.db` de un espacio quitado).
- `ConnectionStrings:Default` de `appsettings.json` pasa a ser solo la **semilla** del primer arranque.

---

## Novedades v1.6 — fix de rendimiento

> **El problema (reportado por el usuario):** escribir en el campo de descripción del inbox se sentía lento, tecla por tecla — sin dictado, solo tecleando.

**La causa** no era el campo, sino lo que se redibujaba alrededor. En React, cambiar un estado re-renderiza todo el componente que lo contiene; el texto de la descripción es estado de la página del inbox, y esa página dibujaba al final una **tira de navegación con un botón por CADA elemento del inbox**. Con los ~5 items de las pruebas era imperceptible; con los **~2.000 items reales**, cada tecla redibujaba ~2.000 botones. Un bug clásico que solo aparece con volumen real.

**El arreglo** (solo presentación, cero cambios de lógica o datos, en [InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx)):
1. **`React.memo` en la tira:** ahora es un componente que solo se re-renderiza si cambian los items o el índice — que no cambian mientras escribes. Escribir ya no la toca.
2. **Ventana de renderizado:** la tira dibuja solo ~25 botones alrededor del elemento actual, con botones "… +N" en los extremos que saltan de a 25 (nadie navegaba scrolleando 2.000 chips; además la página carga más liviana).

**Verificado con el inbox real (2.027 items):** la página pasó de ~2.040 botones en el DOM a **22**, y el tecleo simulado midió **~12 ms por tecla** (fluido: por debajo de los 16 ms de un cuadro de pantalla). El resaltado de hashtags, el dictado y toda la lógica quedaron intactos. Explicación del concepto en [CONCEPTOS.md §38](CONCEPTOS.md).

---

## Novedades v1.7 — fix: clasificar mientras el video se reproduce

> **El problema (reportado por el usuario):** con un video del inbox reproduciéndose en el visor, pulsar **Clasificar** fallaba con *"el archivo está en uso o bloqueado"* — lo que hacía inusable el flujo central (ver el video y clasificarlo es exactamente el caso de uso del PRD).

**La causa era un auto-bloqueo:** quien "usaba" el archivo era la **propia app**. Para reproducir el video, el backend lo transmite al navegador con un stream abierto sobre el archivo, y ese stream se abría (vía `PhysicalFile` de ASP.NET) **sin compartir el permiso de renombrado** (`FileShare.Delete`). En Windows, mover un archivo con handles abiertos solo se permite si esos handles lo comparten — así que el `File.Move` de la clasificación chocaba contra el streaming de la app misma. El mensaje de error funcionaba perfecto; el bloqueado éramos nosotros.

**El arreglo** ([MediaController.cs](backend/MediaOrganizer.API/Controllers/MediaController.cs), un solo archivo): abrir el `FileStream` del streaming explícitamente con `FileShare.ReadWrite | FileShare.Delete` y servirlo con `File(stream, ..., enableRangeProcessing: true)`. Resultado verificado en vivo:

- Clasificar **mientras el video se reproduce** ahora funciona: el archivo se mueve a la carpeta de su categoría…
- …y el stream abierto **sigue reproduciéndose sin cortarse** (en Windows, el handle abierto "sigue" al archivo renombrado).
- Los range requests (saltar dentro del video) se conservan intactos, y el mismo fix cubre **Eliminar** mientras se previsualiza.
- El mensaje "archivo en uso" sigue existiendo para bloqueos **externos** legítimos (ej. el video abierto en VLC), que es lo que el PRD 8.4 quería cubrir.

Explicación del concepto (handles y `FileShare` en Windows) en [CONCEPTOS.md §39](CONCEPTOS.md).

---

## Novedades v1.8 — categorías-icono y clasificación rápida

> PRD "Categorías como iconos + clasificación rápida" (en `docs/prd/`). **Qué cambió y por qué:** el combobox de categorías obligaba a abrir, buscar, seleccionar y luego pulsar Clasificar — demasiados pasos para un flujo de revisión rápido. Ahora las categorías son botones fijos con icono, y los videos que solo necesitan categoría se clasifican de un clic.

### 🎨 Categorías con emoji

- Cada categoría tiene un **emoji propio**, elegible con un selector al crear/editar en la página **Categorías** (paleta de emojis comunes + "sin icono"). Default 📁.
- El emoji se usa en la lista de categorías y, sobre todo, en los **botones del panel de clasificar**.

### 🔘 Botones-icono en vez de combobox

- El panel de clasificar muestra las categorías como **botones (emoji + nombre)** en vez de un desplegable — las reconoces de un vistazo y en posición estable.
- **Orden:** alfabético por defecto (posición estable = memoria muscular al clasificar rápido), con un control **A-Z / Más usadas** para cambiarlo. La preferencia se recuerda. ("Último usado" se descartó a propósito: movería los botones bajo tus dedos.)
- **Modo normal:** clic en una categoría la deja seleccionada hasta que pulsas **Clasificar** (igual que antes, solo cambia la presentación).

### ⚡ Clasificación rápida

- Un toggle **"⚡ Clasificación rápida"** en el panel de clasificar.
- **Solo se puede activar cuando hay un video en pantalla** (deshabilitado con tooltip para imágenes/links). Su estado se recuerda.
- **Con el toggle activo y un video:** tocar una categoría lo **clasifica al instante** (mueve el archivo y avanza al siguiente) sin pedir estrellas ni descripción — un clic por video. Si pusiste estrellas/descripción antes, se guardan igual.
- **Si el elemento no es un video** (imagen/link): el modo rápido no aplica; se usa el flujo normal (seleccionar + Clasificar).

### Cambios internos (v1.8)

- Migración `IconoCategoria` (se aplica sola): columna `Icono` en categorías.
- `CategoriaDto`/`CrearCategoriaRequest`/`RenombrarCategoriaRequest` llevan el emoji; el PUT de categoría edita nombre **e** icono a la vez.
- "Más usadas" usa el conteo que ya devolvía cada categoría — sin backend nuevo. Las preferencias de UI (toggle rápido + orden) viven en `localStorage`, no en la BD (son de interfaz). La clasificación rápida usa el mismo endpoint de siempre; solo cambia cuándo se dispara (al tocar la categoría).
- Selector de emoji propio (paleta curada), sin librería nueva.

---

## Novedades v1.9 — layout del inbox: categorías bajo el video

> Ajuste de presentación sobre la v1.8 (pedido del usuario), cero cambios de lógica o datos, todo en [InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx).

- **Las categorías se movieron a una franja horizontal DEBAJO del video** (junto con el toggle ⚡ y el control de orden A-Z/Más usadas). Optimiza el recorrido ojo→mouse: ves el contenido y tocas la categoría justo abajo. La franja usa `wrap`, así que los botones **se acomodan solos al ancho de la pantalla** (y en pantallas angostas la grilla ya apilaba las columnas).
- **Con el modo rápido activo, el botón 🗑 Eliminar también aparece junto al video**: el ciclo completo de revisión (clasificar de un toque o descartar) ocurre sin viajar al panel. En modo normal, Eliminar sigue en el panel derecho (no se duplica).
- El panel derecho quedó más liviano: estrellas, descripción y las acciones del flujo normal.

---

## Novedades v1.10 — renombrado ES → EN

> Cambio **transversal**: el código, el esquema de la base y el contrato HTTP pasan a inglés. Cero features nuevas y cero cambios de comportamiento. Si eres usuario, lo único que notarás es que **tienes que iniciar sesión otra vez**.

### La convención adoptada

| Qué | Idioma |
|---|---|
| Código: tipos, miembros, variables, nombres de archivo, rutas HTTP, esquema de BD | **inglés** |
| Comentarios educativos | **español** |
| Textos de la interfaz | **español** |
| Documentación | **bilingüe** (`.md` / `.en.md`) |

**No se traducen los nombres propios:** `Organizador`/`MediaOrganizer` (el producto), `organizador.db`, `espacios.json`, la carpeta `_Para eliminar` y el marcador `.organizador-espacio` (ya existen en tu disco), y las claves `organizador_token`/`organizador_email` de localStorage.

### Equivalencias (para leer las Novedades anteriores)

Las secciones **Novedades v1.1 … v1.9** son el registro histórico y **conservan los nombres de su época** a propósito. Esta tabla las traduce:

| Antes | Ahora |
|---|---|
| Tablas `Usuarios`, `Categorias`, `Configuraciones`, `Etiquetas`, `ItemEtiquetas`, `CamposCategoria`, `ItemValoresCampo` | `Users`, `Categories`, `Settings`, `Tags`, `ItemTags`, `CategoryFields`, `ItemFieldValues` (`Items` no cambió) |
| Columnas `Tipo`, `Nombre`, `Estado`, `Estrellas`, `RutaActual`, `CategoriaId` | `Type`, `Name`, `Status`, `Stars`, `CurrentPath`, `CategoryId` |
| `Descripcion`, `DescripcionNormalizada`, `NombreNormalizado`, `UrlOrigen`, `UrlNormalizada` | `Description`, `NormalizedDescription`, `NormalizedName`, `SourceUrl`, `NormalizedUrl` |
| `FechaIngreso`, `FechaClasificacion`, `FechaPublicacion`, `FechaPublicacionConsultada` | `AddedAt`, `ClassifiedAt`, `PublishedAt`, `PublishedAtChecked` |
| `RutaInbox`, `RutaOrganizado`, `RutaParaEliminar` | `InboxPath`, `OrganizedPath`, `ToDeletePath` |
| Rutas `api/categorias`, `api/biblioteca`, `api/configuracion`, `api/etiquetas`, `api/espacios`, `api/descargas`, `api/fechas`, `api/papelera` | `api/categories`, `api/library`, `api/settings`, `api/tags`, `api/workspaces`, `api/downloads`, `api/dates`, `api/trash` |
| Valores `"imagen"`, `"archivo"`, `"pendiente"`, `"clasificado"`, `"faltante"` | `"image"`, `"file"`, `"pending"`, `"classified"`, `"missing"` |

### Qué se hizo

- **Migración `RenombradoEsquemaIngles`**, escrita **a mano**: `RenameTable`/`RenameColumn` en vez del scaffolding automático de EF, que generaba `DropTable`+`CreateTable` y habría **borrado los 15.151 items reales**. Incluye además SQL de datos, porque los enums se guardan como texto.
- **Contrato HTTP** completo en inglés: rutas, propiedades y **valores** (`phase: "downloading"`, `status: "fetched"`, `reason: "batch"`…).
- **Claim JWT** `espacio` → `workspace`, y claves de localStorage `clasif_*` → `classify_*`. Por eso hay que volver a entrar.
- **`appsettings.json`**: sección `Descargas` → `Downloads`. De paso se arregló `Jwt.ExpiracionHoras`, que ya no ligaba con `ExpirationHours` (caía al valor por defecto en silencio).
- **Frontend** completo, incluidos nombres de archivo y carpeta (`biblioteca/` → `library/`…).

### Si actualizas desde una versión anterior

1. **Respalda tus `.db` antes de nada** (copiar los archivos basta).
2. Arranca la app: la migración se aplica sola a la BD del espacio activo.
3. **Activa cada uno de tus otros espacios** una vez, para que también se migren.
4. Vuelve a iniciar sesión.

> ⚠️ Si necesitas volver atrás con `git`, **restaura también las `.db` del respaldo**: el esquema ya está en inglés y el código anterior espera columnas en español.

---

## Novedades v1.11 — previsualización de links y layout del visor

> **No hay migración ni cambios en tus datos.** Nada que hacer al actualizar: arranca la app y ya está.

### Ver de qué trata un link sin abrirlo

Al llegar a un link en el inbox, la app lo consulta sola y te muestra **miniatura, título, duración y canal**, más un distintivo de disponibilidad:

| | Qué significa |
|---|---|
| ✅ **Disponible** | El contenido responde |
| ⛔ **No disponible: privado o eliminado** | El link está muerto |
| ⛔ **Requiere iniciar sesión** | Existe, pero el sitio pide sesión (lo habitual en Facebook e Instagram sin login) |
| ❓ **No se pudo determinar** | No se pudo saber. **Ante la duda no se opina**: ábrelo tú y decide |

- **La primera consulta de cada link tarda 2–5 segundos**; si vuelves al mismo link, es instantánea (queda recordado mientras la app esté abierta).
- **Puedes clasificar sin esperar**: elegir categoría, poner estrellas y guardar funcionan aunque la previsualización siga cargando o falle.
- Si falla, aparece **🔄 Reintentar**; también hay **🔄 Actualizar** para volver a consultar uno que ya se vio.
- **La app no borra nada nunca**, ni siquiera si el link sale ⛔: tú decides.
- La miniatura se muestra **directo desde el sitio**; no se descarga ni ocupa espacio en tu disco.

> **Sobre Facebook e Instagram:** sin sesión iniciada casi siempre dirán "requiere iniciar sesión". **Es lo esperado**, no un fallo: el distintivo te lo dice y abres el link a mano. YouTube y TikTok sí funcionan bien.

### El botón Eliminar, ahora arriba

**🗑 Eliminar pasó a una barra encima del video, la imagen o el link**, en vez de estar abajo en el panel derecho. Está en el mismo sitio para los tres tipos y también en el modo de clasificación rápida, y **no mueve el video** al aparecer. Sigue haciendo exactamente lo mismo que antes: mover a `_Para eliminar`, nunca borrar definitivamente.

En los links, esa misma barra muestra la **fecha de publicación** («📅 Publicado: 25 oct 2009») cuando se conoce, o «Fecha no disponible» si ya se consultó sin éxito. Si todavía no se consultó, no muestra nada.

---

## 8. Solución de problemas

| Síntoma | Causa probable / solución |
|---|---|
| El frontend dice "No se pudo conectar con el servidor" | El backend no está corriendo en el puerto 5058. Levántalo primero. |
| 401 en todo tras un rato | El token JWT expiró (8 h). Vuelve a iniciar sesión. |
| 401 justo después de configurar la clave JWT | Esperado: los tokens firmados con la clave anterior dejan de valer. Vuelve a iniciar sesión. |
| 401 justo después de actualizar a v1.10 | Esperado: cambió el claim del token. Vuelve a iniciar sesión. |
| "Aún no configuraste las rutas…" | Entra a **Configuración** y guarda las dos rutas. |
| No puedo eliminar una categoría | Tiene elementos clasificados; reclasifícalos primero (regla de la v1). |
| Cambié una entidad y falla el arranque | Genera una migración nueva (sección 3) y reinicia. |
| Quiero resetear todo | Borra `backend\MediaOrganizer.API\organizador.db` (los archivos ya organizados NO se tocan). |
| La previsualización de un link tarda o no aparece | Normal la primera vez (2–5 s). Si falla, usa 🔄 Reintentar. Puedes clasificar igual sin esperarla. |
| Todos mis links de Facebook dicen "requiere iniciar sesión" | Esperado: sin sesión, Facebook no deja ver el contenido a la app. Ábrelos a mano. |
| La previsualización no muestra miniatura ni título | El sitio no las publica. Si el distintivo dice ✅, el link está vivo igual. |
