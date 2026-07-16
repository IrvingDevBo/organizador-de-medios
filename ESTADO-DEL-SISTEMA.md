# 📸 ESTADO DEL SISTEMA — Organizador Personal de Medios

> **Qué es este documento.** El *snapshot*: la foto de lo que EXISTE hoy en el
> sistema. Es el documento que se le entrega a un chat generador de PRDs para
> que proponga la siguiente fase sin re-proponer lo ya construido.
>
> **Se REESCRIBE entero cada fase** (no es aditivo). Si lo que lees aquí no
> coincide con el código, gana el código y este archivo está en deuda.
>
> **Versión:** v1.10 · **Actualizado:** 2026-07-16 · **Estado:** funcional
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
| **Versión** | v1.10 (renombrado ES→EN completo) |
| **Estado** | Funcional, en uso real |
| **Backend** | 102 archivos `.cs`, ~8.400 líneas |
| **Frontend** | 36 archivos `.ts`/`.tsx`, ~3.700 líneas |
| **Migraciones EF** | 8 |
| **Tests automatizados** | ❌ ninguno (ver §8) |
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
  JwtBearer **8.0.11** · Swashbuckle **6.9.0**

**Frontend — React + Vite + TypeScript**
- React **19.2** · Vite **8.1** · TypeScript **6.0** · Mantine **8.3** ·
  axios **1.18** · react-router-dom **7.18** · Node **24.16**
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
| **v1.10** | **Renombrado ES→EN: código, esquema de BD y contrato HTTP** |

---

## 8. Límites conocidos y deuda técnica

- **Sin tests automatizados.** La verificación es manual: ejecutar la API y usar
  la app en el navegador. Ha sido eficaz (todos los bugs registrados aparecieron
  ejecutando, ninguno compilando), pero no protege contra regresiones.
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

---

## 9. Datos y seguridad del entorno

- Espacios: **Personal** → `D:\Medios\` · **videos** → `D:\Videos\`
- Las BDs y `espacios.json` están en `.gitignore`: **los datos del usuario nunca
  entran al repositorio**. El respaldo es copiar los archivos.
- Backup previo a la migración v1.10: `_backups/2026-07-16_1124/`.
- `tools/` (yt-dlp.exe, ffmpeg.exe) tampoco se versiona: se re-descarga.

---

## 10. Lo siguiente (no decidido)

Candidatos naturales, en orden de valor aparente:
1. **Medir y arreglar el rendimiento con 13k items** — es el único riesgo conocido
   sobre datos reales.
2. **Tests automatizados** de las funciones puras (`UrlNormalizer`,
   `TextNormalizer`, `HashtagExtractor`, `SupportedFormats`): son puras, sin I/O,
   y hoy no tienen red de seguridad.
3. **Fase 2 del formato híbrido**: darle interfaz a los campos por categoría.
