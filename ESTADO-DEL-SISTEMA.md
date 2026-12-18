# 📸 ESTADO DEL SISTEMA — Organizador Personal de Medios

> **Qué es este documento.** El *snapshot*: la foto de lo que EXISTE hoy en el
> sistema. Es el documento que se le entrega a un chat generador de PRDs para
> que proponga la siguiente fase sin re-proponer lo ya construido.
>
> **Se REESCRIBE entero cada fase** (no es aditivo). Si lo que lees aquí no
> coincide con el código, gana el código y este archivo está en deuda.
>
> **Versión:** v1.11 + preparación para publicar · **Actualizado:** 2026-12-18 · **Estado:** funcional, repositorio público
>
> 🇬🇧 English version: [ESTADO-DEL-SISTEMA.en.md](ESTADO-DEL-SISTEMA.en.md)

---

## 1. Qué hace la aplicación

App **local** (un solo usuario, en su PC) para ordenar el material que se
acumula en WhatsApp y redes: videos, imágenes y links. El flujo central es
vaciar un *inbox* elemento por elemento — ver el contenido, asignarle una
categoría obligatoria y estrellas opcionales — y que el archivo se **mueva
físicamente** a la carpeta de esa categoría.

**Principio rector:** los archivos son del usuario. La app nunca borra nada de
forma permanente ni sobrescribe un archivo existente.

---

## 2. Estado actual, de un vistazo

| | |
|---|---|
| **Versión** | v1.11 (previsualización de links + layout del visor) + preparación para publicar (dic-2026) |
| **Estado** | Funcional, en uso real |
| **Backend** | 108 archivos `.cs`, ~8.900 líneas |
| **Frontend** | 40 archivos `.ts`/`.tsx`, ~4.000 líneas |
| **Migraciones EF** | 7 (ni v1.11 ni la publicación agregaron ninguna: el esquema no cambió) |
| **Tests automatizados** | ✅ 54 tests unitarios (xUnit) de la política pura, en `backend/MediaOrganizer.Tests` · CI en GitHub Actions |
| **Datos reales** | 2 espacios: **Personal** (2.028 items) y **videos** (13.123) |

---

## 3. Stack real (versiones verificadas hoy)

**Backend — .NET, Clean Architecture en 4 capas**
`Domain` → `Application` → `Infrastructure` → `API`. Las dependencias apuntan
siempre hacia adentro.

- SDK instalado: **.NET 10.0.203**. Los proyectos son **net8.0**; `Infrastructure`
  y `API` son `net8.0-windows` + `UseWindowsForms` (para la papelera de Windows).
  Como no hay runtime 8 instalado, se ejecuta con `RollForward=LatestMajor`.
- EF Core **8.0.11** + SQLite · FluentValidation **11.9.2** ·
  JwtBearer **8.0.11** · Swashbuckle **6.9.0** · SQLitePCLRaw **2.1.14** (fijado a mano, ver §9)
- Tests: xUnit **2.9.3** · Microsoft.NET.Test.Sdk **17.14.1** (proyecto `net8.0` con `RollForward=LatestMajor`)

**Frontend — React + Vite + TypeScript**
- React **19.2** · Vite **8.4** · TypeScript **6.0** · Mantine **8.3** ·
  axios **1.22** · react-router-dom **7.18** · Node **24.24**
- Arquitectura por *features*. Puerto **5173 fijo** (el CORS del backend lo exige;
  se descartó el proxy de Vite).

---

## 4. Convenciones de idioma (v1.10 — importante)

| Qué | Idioma |
|---|---|
| Código: tipos, miembros, variables, archivos, rutas HTTP, esquema de BD | **inglés** |
| Comentarios educativos | **español** |
| Textos de la interfaz | **español** |
| Documentación | **bilingüe** (`.md` español / `.en.md` inglés) |

**Nombres propios que NO se traducen:** `Organizador`/`MediaOrganizer` (el
producto), `organizador.db`, `espacios.json`, la carpeta `_Para eliminar` y el
marcador `.organizador-espacio` (existen en el disco del usuario), y las claves
`organizador_token`/`organizador_email` de localStorage.

---

## 5. Modelo de datos (esquema real)

Tablas: `Users`, `Categories`, `Items`, `Settings`, `Tags`, `ItemTags`,
`CategoryFields`, `ItemFieldValues`.

> ⚠️ La tabla de `MediaItem` se llama **`Items`**, no `MediaItems`: EF toma el
> nombre del `DbSet`, no el del tipo.

**`Items`** (la entidad central) — `Id`, `Type`, `Name`, `CurrentPath`, `Url`,
`CategoryId`, `Stars`, `Status`, `AddedAt`, `ClassifiedAt`, `Description`,
`NormalizedDescription`, `NormalizedName`, `SourceUrl`, `NormalizedUrl`,
`PublishedAt`, `PublishedAtChecked`.

**Enums, persistidos como TEXTO** (`HasConversion<string>`: se guarda el *nombre
del miembro*, no un número):
- `ItemType`: `Video` · `Image` · `Link` · `File`
- `ItemStatus`: `Inbox` · `Pending` · `Classified` · `Missing`

**Índices:** `IX_Items_Status`, `IX_Items_CategoryId`, `IX_Items_NormalizedName`,
`IX_Items_NormalizedUrl` (UNIQUE — red de seguridad contra links duplicados),
`IX_Users_Email` (UNIQUE), `IX_Categories_Name` (UNIQUE), `IX_Tags_Name` (UNIQUE).

**Columnas "sombra" normalizadas** (`NormalizedName`, `NormalizedDescription`):
SQLite no sabe quitar acentos en SQL, así que se guardan pre-normalizadas y las
mantiene el `DbContext` al guardar — ningún servicio puede olvidarse.

**`CategoryFields` / `ItemFieldValues`**: esquema de la *fase 2* del PRD de
formato híbrido. Existen las tablas pero **no hay interfaz ni lógica**; es
intencional.

---

## 6. Contrato HTTP (todo en inglés desde v1.10)

**Rutas:** `api/auth` · `api/categories` · `api/inbox` · `api/items` ·
`api/library` · `api/links` · `api/tags` · `api/settings` · `api/media` ·
`api/downloads` · `api/dates` · `api/trash` · `api/workspaces`

**Valores de enum en el JSON** (minúsculas): `type`: `video|image|link|file` ·
`status`: `inbox|pending|classified|missing`

**Otros valores del contrato:**
- `LinkPreviewDto.availability`: `available` · `unavailable` · `login_required` ·
  `unknown` (v1.11)
- `LinkPreviewDto.source`: `ytdlp` · `opengraph` · `none` (v1.11)
- `DownloadStatusDto.phase`: `downloading` · `saving` · `success` · `error`
- `DatesUpdateStatusDto.phase`: `processing` · `completed` · `cancelled`
- `PublishedDateResultDto.status`: `fetched` · `no_date` · `failed`
- `SkippedLinkDto.reason`: `inbox` · `pending` · `classified` · `batch`
- `DownloadStatusDto.errorType`: nombres de `DownloadErrorType` (`NotAVideo`,
  `PrivateOrDeleted`, `LoginRequired`, `NotAllowed`, `Network`, `SizeExceeded`,
  `Unknown`)

**Auth:** JWT Bearer. El token lleva el claim **`workspace`**: un token de un
espacio es rechazado (401) en otro. `api/media` acepta el token por query string
(`?access_token=`) porque las etiquetas `<video>`/`<img>` no pueden mandar headers.

`api/workspaces` es **`[AllowAnonymous]`** a propósito: el login necesita listar
y activar espacios antes de que exista un token.

---

## 7. Features construidas (v1.0 → v1.10)

| Versión | Qué aporta |
|---|---|
| v1.0 | Inbox, clasificar, categorías con carpeta física, biblioteca, links, auth JWT |
| v1.1 | Descripción con #hashtags + dictado por voz; búsqueda; convertir link→video |
| v1.2 | Links duplicados (URL normalizada + índice UNIQUE); descarga directa con yt-dlp |
| v1.3 | Fecha de publicación de los links (yt-dlp metadatos + Open Graph) |
| v1.4 | Inbox recursivo; carpeta propia "Para eliminar" en vez de la papelera de Windows |
| v1.5 | Espacios de trabajo: varias bibliotecas, cada una con su `.db` |
| v1.6 | Fix de rendimiento del inbox (React.memo + ventana de renderizado) |
| v1.7 | Fix: clasificar mientras el video se reproduce |
| v1.8 | Iconos por categoría y modo de clasificación rápida |
| v1.9 | Layout del inbox: categorías bajo el video |
| v1.10 | Renombrado ES→EN: código, esquema de BD y contrato HTTP |
| **v1.11** | **Previsualización automática de links + "Eliminar" y fecha encima del visor** |

### Qué aporta v1.11 en detalle

**Previsualización de links sin abrirlos** (`GET api/links/{id}/preview`). Al
mostrarse un link en el inbox se consulta sola y devuelve miniatura, título,
duración, canal y un badge de disponibilidad: ✅ disponible · ⛔ no disponible
(privado/eliminado) · ⛔ requiere iniciar sesión · ❓ desconocido.

- **Fuente primaria yt-dlp** (`--dump-json`, sin descargar) y **respaldo Open
  Graph** cuando el link no es un video. Reutiliza el yt-dlp de v1.2 y el
  lector de meta-tags de v1.3; no se agregó ninguna librería.
- **Nada se persiste**: los metadatos se cachean **en memoria** por
  `NormalizedUrl` (24 h o lo que viva el proceso). El esquema de BD **no
  cambió** — v1.11 no tiene migraciones.
- La miniatura es **remota**: el `<img>` apunta al sitio, no se descarga.
- La preview **nunca bloquea la clasificación** ni cancela nada del item.

**Barra del item encima del visor.** "Eliminar" pasó a una barra única sobre el
reproductor/visor, igual para video, imagen y link, y también en modo rápido.
Para links muestra además la fecha de publicación («📅 Publicado: 25 oct 2009»,
o «Fecha no disponible» si ya se consultó sin éxito).

Archivos nuevos: `LinkPreviewMapper` y `YtDlpErrorClassifier` (política pura,
Application), `ILinkPreviewFetcher`, `LinkPreviewService`, `LinkPreviewFetcher`,
`CachedLinkPreviewFetcher`, `OpenGraphReader` (Infrastructure), y en el frontend
`ItemHeaderBar`, `LinkPreviewPanel`, `useLinkPreview`, `linkPreviewService`.

### Preparación para publicar (diciembre de 2026)

Sin features nuevas ni cambios de esquema. Lo que cambió para hacer público el
repositorio como portafolio:

- **README nuevo de portafolio.** El README técnico anterior pasó a ser
  [GUIA-TECNICA.md](GUIA-TECNICA.md), con el historial de Git intacto.
- **Clave JWT fuera del repo:** `appsettings.json` trae un placeholder y la clave
  real va en *user secrets* (`UserSecretsId` en el `.csproj` de la API). Si la app
  arranca con el placeholder, lo avisa en el log.
- **Tests y CI:** proyecto `MediaOrganizer.Tests` (xUnit, 54 tests) y
  `.github/workflows/ci.yml` (backend en Windows, frontend en Linux).
- **Seguridad:** yt-dlp recibe los argumentos con `ArgumentList` y `--` en los tres
  lugares que lo invocan; los nombres de categoría rechazan `.`, `..` y el punto o
  espacio final (`CategoryFolderName.IsSafe`). Detalle en §9.
- **Dependencias:** `npm audit fix` (axios, follow-redirects, nanoid y postcss:
  0 vulnerabilidades) y SQLitePCLRaw fijado en 2.1.14.
- **Menores:** `TrashController.Empty` pasó a `EmptyTrash` (la ruta sigue siendo
  `POST api/trash/empty`), se borraron los restos sin uso de la plantilla de Vite (imágenes, íconos y su README) y se
  agregó `LICENSE` (todos los derechos reservados).

---

## 8. Límites conocidos y deuda técnica

- **Los tests cubren solo la política pura.** Los servicios, el acceso a disco y
  el frontend se siguen verificando a mano: ejecutar la API y usar la app en el
  navegador. Ha sido eficaz (todos los bugs registrados aparecieron ejecutando,
  ninguno compilando), pero esas partes no tienen red contra regresiones.
- **Registro abierto y endpoints de espacios sin sesión.** Cualquiera que llegue a
  la API puede registrarse y ver la biblioteca del espacio activo, y listar,
  crear o activar espacios. Es aceptable porque la API solo escucha en
  `localhost`; exponerla en una red exige cambiarlo antes.
- **Rendimiento a 13k items sin medir.** El fix v1.6 se midió con ~2.000. En
  Personal (1.999 items) `GET /api/inbox` responde en **20 ms / 825 KB**. Para
  medir el espacio "videos" (13.123) hacen falta sus credenciales.
- **Dos versiones de `dotnet ef` conviven**: el manifiesto local
  (`backend/dotnet-tools.json`) fija **8.0.11**, pero en el PATH hay un
  `dotnet ef` global **10.0.10**. Ambos funcionan contra EF Core 8; solo conviene
  saber cuál se está usando al generar migraciones.
- **Fase 2 del formato híbrido** (`CategoryFields`/`ItemFieldValues`): esquema sin
  uso.
- **Documentación bilingüe = dos copias de cada documento.** Riesgo asumido
  conscientemente en v1.10; la propia metodología advierte que las copias
  divergen. Al tocar un `.md` hay que tocar su `.en.md`.
- **Los acortadores de URL no se resuelven** al detectar duplicados (requeriría red).
- **v1.11 — La detección del muro de login es una heurística.** Facebook e
  Instagram responden **HTTP 200** sirviendo su pantalla de "inicia sesión", así
  que el código HTTP no alcanza y hay que mirar el título de la página
  (`LinkPreviewMapper.LooksLikeLoginWall`). Si cambian ese texto, esos links
  volverán a mostrarse como ✅ hasta que se agregue la frase nueva a la lista.
- **v1.11 — La preview tarda 2–5 s la primera vez** por link (la segunda es
  instantánea por el caché). Es el costo de consultar de verdad al sitio; si
  molesta en uso real, pasar a "bajo demanda" es quitar el disparo automático
  del `useEffect` de `useLinkPreview` y dejar el botón.
- **v1.11 — Tasa de éxito en Facebook/Instagram: baja y esperada.** Sin sesión
  devuelven el muro de login; el badge lo comunica y el usuario abre el link a
  mano. Es el comportamiento previsto, no un fallo. La mayor parte del inbox
  Personal (2.002 links) es de estas dos plataformas, así que el badge más
  frecuente será ⛔ "requiere iniciar sesión".

---

## 9. Datos y seguridad del entorno

- Espacios: **Personal** → `D:\Medios\` · **videos** → `D:\Videos\`
- Las BDs y `espacios.json` están en `.gitignore`: **los datos del usuario nunca
  entran al repositorio**. El respaldo es copiar los archivos.
- Backup previo a la migración v1.10: `_backups/2026-07-16_1124/`.
- `tools/` (yt-dlp.exe, ffmpeg.exe) tampoco se versiona: se re-descarga.
- **Repositorio público** (dic-2026): se publica una **copia de exportación** con
  el historial reescrito (sin la clave JWT vieja y con el correo noreply de
  GitHub), generada por `scripts/exportar-portafolio.ps1`. Este repo de trabajo no
  se sube nunca: un hook `pre-push` lo bloquea.
- **Clave JWT:** en *user secrets* (`dotnet user-secrets list` en
  `backend/MediaOrganizer.API`). La de `appsettings.json` es pública y solo de ejemplo.
- **Procesos externos:** los argumentos de yt-dlp van uno por uno en
  `ArgumentList`, más `--` antes de la URL. Antes se armaban en un solo string con
  comillas, y una URL con comillas podía cerrar la suya e inyectar opciones como
  `--exec`. No era explotable porque el regex que extrae URLs ya excluye comillas
  y espacios, pero esa protección vivía en otra capa.
- **Nombres de categoría = carpetas:** además de los caracteres inválidos de
  Windows, se rechazan `.` y `..` (path traversal: `..` apuntaba a la carpeta padre
  de Organizado) y el punto o espacio final, que Windows recorta.
- **Lo revisado y correcto:** `GET api/media/{id}` sirve la ruta guardada en la BD,
  no una que venga en la petición; la subida de archivos usa `Path.GetFileName` y
  `FileMode.CreateNew` (nunca sobrescribe); los nombres de espacio se convierten
  en un *slug* de letras, dígitos y guiones.

---

## 10. Lo siguiente (no decidido)

Candidatos naturales, en orden de valor aparente:
1. **Medir y arreglar el rendimiento con 13k items** — es el único riesgo conocido
   sobre datos reales.
2. **Ampliar los tests** más allá de la política pura: los servicios de
   Application con repositorios falsos (clasificar, deduplicar, espacios) y el
   frontend. La política pura ya está cubierta desde dic-2026.
3. **Validar la preview automática con uso real** — la única forma de saber si
   los 2–5 s por link molestan es usar el inbox unos días. El cambio a "bajo
   demanda" ya está previsto y es pequeño.
4. **Fase 2 del formato híbrido**: darle interfaz a los campos por categoría.
