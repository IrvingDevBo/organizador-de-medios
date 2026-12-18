# 📁 Personal Media Organizer — Technical guide

> 🇪🇸 Versión en español: [GUIA-TECNICA.md](GUIA-TECNICA.md) · 🏠 Project overview: [README.en.md](README.en.md) · 📸 Current system state: [ESTADO-DEL-SISTEMA.en.md](ESTADO-DEL-SISTEMA.en.md)
>
> This document was the README until December 2026, when the README became the portfolio overview. Everything technical stays here: installing, running, using the app, the API and what's new in each version.

A **local** web app for organizing videos, images and links piled up from WhatsApp: you review your *inbox* folder, assign a category and stars, and the app **physically moves** each file into its category folder, recording the metadata in a SQLite database.

> **🆕 v1.1 (July 2026):** descriptions with **voice dictation** and **#hashtags** that become filterable tags, **extended search** in the library (text + tags, live and accent-insensitive), and **convert a link into a video** by attaching the downloaded file. See [What's new in v1.1](#whats-new-in-v11) and the PRDs under `docs/prd/`.
>
> **🆕 v1.2 (July 2026):** **link deduplication** (repeats are dropped automatically, with URL normalization and a cleanup button) and **direct download**: the app downloads the link's video with yt-dlp and saves it already classified, in one click. See [What's new in v1.2](#whats-new-in-v12).
>
> **🆕 v1.3 (July 2026):** **link publication date** — the app uses yt-dlp to find out when the content was originally published, per link or in a batch to catch up the inbox. See [What's new in v1.3](#whats-new-in-v13).
>
> **🆕 v1.4 (July 2026):** **recursive inbox scanning** (videos are found even inside subfolders, at any depth) and an **app-owned trash**: on delete, the file goes to a "Para eliminar" folder that you empty manually. See [What's new in v1.4](#whats-new-in-v14).
>
> **🆕 v1.5 (July 2026):** **workspaces** — several independent libraries (each with its own DB, folders and user). At login you pick the workspace BEFORE the credentials, and you can create/switch/rename workspaces from within the app, without restarting anything. See [What's new in v1.5](#whats-new-in-v15).
>
> **🔧 v1.6 (July 2026):** **performance fix** — typing in the description field felt slow with large inboxes (~2,000 items). See [What's new in v1.6](#whats-new-in-v16--performance-fix).
>
> **🔧 v1.7 (July 2026):** **self-lock fix** — classifying a video while it was playing failed with "file in use": the thing locking it was the app's own streaming. See [What's new in v1.7](#whats-new-in-v17--fix-classifying-while-the-video-plays).
>
> **🆕 v1.8 (July 2026):** **categories as icon buttons** (emoji + name) and **quick classify** — with the toggle on, tapping a category classifies a video instantly. See [What's new in v1.8](#whats-new-in-v18--category-icons-and-quick-classify).
>
> **🔤 v1.10 (July 2026):** **ES → EN rename** — the code, the database schema and the HTTP contract move to English; comments and the interface stay in Spanish. No new features. **You will have to log in again.** See [What's new in v1.10](#whats-new-in-v110--es--en-rename).

- **Backend:** .NET 8 (ASP.NET Core Web API) · Clean Architecture · EF Core + SQLite · JWT · Swagger
- **Frontend:** React 19 + Vite + TypeScript · feature-folder architecture · axios · Context API · **Mantine** (UI)

---

## 1. Prerequisites

| Tool | Minimum version | Check with |
|---|---|---|
| .NET SDK | 8.0 (works with the installed SDK 10) | `dotnet --version` |
| Node.js | 18+ | `node --version` |
| npm | 9+ | `npm --version` |
| Windows | 10/11 (the Recycle Bin and Explorer use Windows APIs) | — |

> **A note on .NET:** the project targets `net8.0`, but includes `<RollForward>LatestMajor</RollForward>`, so it runs fine on the .NET 10 runtime (which is what is installed on this machine). Nothing extra needs installing.

---

## 2. Installation

```powershell
# 1. Backend: restore NuGet packages
cd D:\Organizador\backend
dotnet restore

# 2. Frontend: install npm dependencies
cd D:\Organizador\frontend
npm install
```

**3. Your own JWT key (once).** The key in `appsettings.json` is a sample value, because the repository is public: with it anyone could sign valid tokens. The real one is stored with *user secrets*, outside the repo, in your Windows profile, and in Development mode it overrides the sample one:

```powershell
cd D:\Organizador\backend\MediaOrganizer.API
dotnet user-secrets set "Jwt:Key" "<a random key of 32+ characters>"
```

If you skip it, the app still starts but warns in the log (`Jwt:Key usa el valor de ejemplo`). Changing the key invalidates open sessions: you will need to log in again.

**4. Download engine (optional).** Direct download, publication date and link preview use **yt-dlp** and **ffmpeg**, which are not in the repository. Put them in the `tools\` folder at the project root:

```powershell
cd D:\Organizador
New-Item -ItemType Directory -Force tools
Invoke-WebRequest "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe" -OutFile "tools\yt-dlp.exe"
# ffmpeg.exe and ffprobe.exe: download the "essentials" build from https://www.gyan.dev/ffmpeg/builds/
# and copy both .exe files from its bin\ folder into tools\
```

Without them everything else works; those buttons stay disabled with the reason.

**5. Tests.** The unit tests (xUnit) cover the pure policy: URL normalization, hashtags, accent-insensitive search, yt-dlp error classification, link preview and category name validation.

```powershell
dotnet test D:\Organizador\backend\MediaOrganizer.slnx
```

---

## 3. Database (EF Core Code First + migrations)

The database is **a single file** (`organizador.db`) created under `backend\MediaOrganizer.API\`. Backing it up = copying that file.

**You do not need to do anything:** on startup the API runs `db.Database.Migrate()` and applies pending migrations automatically (creating the file and the tables the first time).

If you prefer to do it manually, or to create new migrations after changing entities:

```powershell
cd D:\Organizador\backend

# The machine has the .NET 10 runtime; this variable lets the .NET 8 EF tool run:
$env:DOTNET_ROLL_FORWARD = 'LatestMajor'

# Apply migrations to the database:
dotnet ef database update --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API

# Create a new migration (after modifying entities):
dotnet ef migrations add MigrationName --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
```

> `dotnet-ef` is already installed as a local tool (see `backend/dotnet-tools.json`). If you clone the project on another machine: `dotnet tool restore`.

---

## 4. Running the application

You need **two terminals** (backend and frontend):

**Terminal 1 — Backend (port 5058):**
```powershell
cd D:\Organizador\backend\MediaOrganizer.API
dotnet run
```
Wait for `Now listening on: http://localhost:5058`.

**Terminal 2 — Frontend (port 5173):**
```powershell
cd D:\Organizador\frontend
npm run dev
```

Open **http://localhost:5173** in your browser.

- Swagger (to test the API directly): **http://localhost:5058/swagger**

---

## 5. First use, step by step

1. **Register** at http://localhost:5173/register (email + a password of 8+ characters). You are logged in automatically.
2. Go to **Configuración** (Settings) and define your paths, for example:
   - Inbox: `D:\Medios\Inbox`
   - Organized: `D:\Medios\Organizado`
   (if the folders do not exist, the app creates them).
3. Go to **Categorías** (Categories) and create your own (e.g. *Cocina*, *Trabajo*, *Cuidado del Hogar*). Each one creates its physical folder under `D:\Medios\Organizado\<Category>\`.
4. Copy videos/images into your inbox folder and open **Inbox**: the app scans it (including **all subfolders**, v1.4) and shows them one by one. Assign a category (+ optional stars) and press **Clasificar y mover** — the file is physically moved into the category folder. You can also **Saltar** (skip) or **Eliminar** (delete — since v1.4 it goes to the **"Para eliminar"** folder, which you empty whenever you want; there is never automatic permanent deletion).
5. In **Links** paste URLs (or import the `.txt` export of a WhatsApp chat): the extracted links enter the inbox. From the inbox you can classify them or leave them **Pendientes** (pending); the pending queue lives on the Links page.
6. In **Biblioteca** (Library) filter by category, minimum stars, type or text; from there you can view the content, change stars, **reclassify** (moves the file to the new folder), open the location in Explorer (📂) or delete.

> The interface is in Spanish by design — see [What's new in v1.10](#whats-new-in-v110--es--en-rename).

---

## 6. Testing the API with Swagger and JWT

1. Open http://localhost:5058/swagger.
2. Run `POST /api/auth/register` (or `/login` if you already have a user) with:
   ```json
   { "email": "you@email.com", "password": "aSecurePassword" }
   ```
3. Copy the `token` value from the response (without quotes).
4. Press the **Authorize** 🔓 button (top right), paste the token and confirm. Do *not* type the word "Bearer": it is prepended automatically.
5. You can now test any protected endpoint. Without a token they answer **401**.

With `curl`:
```bash
TOKEN=$(curl -s -X POST http://localhost:5058/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"you@email.com","password":"aSecurePassword"}' | sed -E 's/.*"token":"([^"]+)".*/\1/')

curl -H "Authorization: Bearer $TOKEN" http://localhost:5058/api/inbox
```

### Main endpoints

> 🔤 **Routes are in English as of v1.10.** If you are coming from an earlier
> version, the mapping table is in [What's new in v1.10](#whats-new-in-v110--es--en-rename).

| Method and route | What it does |
|---|---|
| `POST /api/auth/register` · `POST /api/auth/login` | Get a JWT token (public) |
| `GET/PUT /api/settings` | Inbox and organized folder paths |
| `GET/POST /api/categories` · `PUT/DELETE /api/categories/{id}` | Category CRUD (with physical folder) |
| `GET /api/inbox` | Scan the inbox and sync with the DB |
| `POST /api/items/{id}/classify` | Classify/reclassify (moves the file) |
| `POST /api/items/{id}/pending` | Leave a link pending |
| `PUT /api/items/{id}/stars` | Change the rating |
| `DELETE /api/items/{id}` | Delete (file → "Para eliminar" folder, v1.4) |
| `POST /api/items/{id}/open-location` | Open Explorer with the file selected |
| `POST /api/links` · `GET /api/links/pending` | Add links / pending queue |
| `GET /api/library?categoryId&minStars&type&q` | Filtered search — v1.1: `q` accepts AND terms and `#tags` |
| `GET /api/media/{id}?access_token=...` | Video/image streaming (range requests) |
| `GET /api/tags` | Existing tags with usage count (v1.1) |
| `PUT /api/items/{id}/description` | Edit the description; re-syncs tags (v1.1) |
| `POST /api/items/{id}/convert-to-video` | Turns a link into a video: multipart (`file`, `categoryId`, `stars`, `description`) (v1.1) |
| `GET /api/links/duplicates` · `POST /api/links/remove-duplicates` | Count and clean duplicate links (v1.2) |
| `GET /api/downloads/engine` | Are yt-dlp + ffmpeg available? (v1.2) |
| `POST /api/downloads` · `GET /api/downloads/current` · `POST /api/downloads/cancel` | Direct download: start / progress by polling / cancel (v1.2) |
| `POST /api/items/{id}/published-date` | Fetch a link's publication date (v1.3) |
| `POST /api/dates/update` · `GET /api/dates/current` · `POST /api/dates/cancel` | Dates batch: start / progress / cancel (v1.3) |
| `GET /api/trash` · `POST /api/trash/open` · `POST /api/trash/empty` | "Para eliminar" folder: info / open in Explorer / empty (v1.4) |
| `GET /api/workspaces` · `POST /api/workspaces` · `POST /api/workspaces/activate` · `PUT/DELETE /api/workspaces/{name}` | Workspaces: list / create / activate / rename / remove — anonymous, login uses them before authenticating (v1.5) |

**JSON values** (v1.10): `type` is `video|image|link|file` and `status` is
`inbox|pending|classified|missing`.

---

## 7. Folder structure

```
D:\Organizador\
├── backend\
│   ├── MediaOrganizer.slnx              ← .NET solution
│   ├── dotnet-tools.json                ← local dotnet-ef tool
│   ├── MediaOrganizer.Domain\           ← LAYER 1: core (no dependencies)
│   │   ├── Entities\                    ←   User, Category, MediaItem, Settings, Tag, ItemTag…
│   │   ├── Enums\                       ←   ItemType, ItemStatus
│   │   ├── Common\                      ←   TextNormalizer, UrlNormalizer (pure functions)
│   │   └── Interfaces\                  ←   IRepository<T>, specific repos, IUnitOfWork
│   ├── MediaOrganizer.Application\      ← LAYER 2: use cases
│   │   ├── Common\                      ←   exceptions, JwtSettings, supported formats
│   │   ├── DTOs\                        ←   API input/output objects
│   │   ├── Interfaces\                  ←   IFileSystemService, IJwtTokenGenerator, IPasswordHasher…
│   │   ├── Mapping\                     ←   entity→DTO mapping (extension methods)
│   │   ├── Services\                    ←   Auth, Inbox, Category, MediaItem, Link, Library, Settings…
│   │   ├── Validators\                  ←   FluentValidation rules
│   │   └── DependencyInjection.cs       ←   the layer's DI registration
│   ├── MediaOrganizer.Infrastructure\   ← LAYER 3: concrete implementations
│   │   ├── Persistence\                 ←   AppDbContext (EF Core), repositories, UnitOfWork
│   │   ├── Migrations\                  ←   Code First migrations
│   │   ├── Services\                    ←   FileSystemService (disk/trash), JWT, PBKDF2, yt-dlp
│   │   └── DependencyInjection.cs
│   └── MediaOrganizer.API\              ← LAYER 4: HTTP
│       ├── Controllers\                 ←   Auth, Settings, Categories, Inbox, Items, Links, Library, Media…
│       ├── Middleware\                  ←   ExceptionHandlingMiddleware (global errors)
│       ├── Program.cs                   ←   composition root: DI + JWT + Swagger + pipeline
│       ├── appsettings.json             ←   SQLite connection, JWT key, CORS, Downloads
│       ├── espacios.json                ←   (not versioned) workspace registry
│       └── organizador.db               ←   (not versioned) THE database
├── frontend\
│   └── src\
│       ├── main.tsx                     ← entry point (MantineProvider + Router + AuthProvider)
│       ├── theme.ts                     ← Mantine theme (color, radii, font)
│       ├── App.tsx                      ← route definitions (public and protected)
│       ├── types.ts                     ← types mirroring the backend DTOs
│       ├── lib\                         ← apiClient (axios + JWT interceptors) and shared APIs
│       ├── components\                  ← shared: Layout, StarRating, MediaPreview, DescriptionInput
│       └── features\                    ← FEATURE-FOLDER ARCHITECTURE
│           ├── auth\                    ←   AuthContext, useAuth, ProtectedRoute, Login/Register
│           ├── settings\                ←   page + service
│           ├── categories\              ←   page + service + useCategories
│           ├── inbox\                   ←   page + service + useInbox (review flow)
│           ├── links\                   ←   input + .txt import + pending queue
│           └── library\                 ←   page + service + useLibrary (filters)
├── README.md                            ← the Spanish version of this file
├── ESTADO-DEL-SISTEMA.md                ← the snapshot: what exists today (rewritten each phase)
├── CONCEPTOS.md                         ← guide to every concept and pattern used
├── ARQUITECTURA.md                      ← diagrams (Mermaid) and responsibilities
├── COMANDOS.md                          ← every command + instructive bugs
└── INVENTARIO-DOCUMENTOS.md             ← which document is for what
```

> Frontend folder names are in English as of v1.10; the backend already was.
> See [What's new in v1.10](#whats-new-in-v110--es--en-rename).

Each frontend *feature* groups **its own** components, hooks, services and types: to understand or modify "links", everything is in `features/links/`.

---

## What's new in v1.1

> This section documents the three features added in July 2026 on top of v1.0 (the full PRDs are in `docs/prd/`). **What changed and why:** v1.0 only allowed searching by name/URL, and classified links were fragile (content can be deleted from the platform). v1.1 adds context (descriptions), frictionless structure (hashtags → tags) and permanence (saving a link's actual video).

### 📝 Description with hashtags and dictation (PRD "Hybrid format")

When classifying (inbox, pending links) and when editing from the library (**✏ Descripción** button):

- Write free text and add `#tags` anywhere: they are **highlighted live** and become filterable tags on save. The text is the source of truth: if you edit and remove a `#tag`, the tag is removed from the item.
- Typing `#` brings up **autocomplete** with your existing tags (avoids accidentally creating both `#receta` and `#recetas`).
- `#Rápido` and `#rapido` are the **same tag** (normalized without case or accents); the form you first typed is what gets displayed.
- **Voice dictation** 🎤 (Chrome/Edge): press the microphone and speak; say *"hashtag receta"* (or *"etiqueta receta"*) and it becomes `#receta`. ⚠️ The only feature that requires internet: the browser processes the audio online.

### 🔎 Extended library search (PRD "Search")

- A main search bar that searches **description, file name and URL**, with **live** results as you type (250 ms debounce, no "search" button).
- Syntax: `salteñas masa` = both terms (AND) · `#receta` = exact tag · `#receta horno` = tag AND text. All **accent-insensitive**: "saltenas" finds "salteñas".
- Combines with the existing category/stars/type filters; **active filters** are shown as chips with an individual ✕ and a "Limpiar todo" button.
- Each item's tags are **clickable chips** (click = added to the search) and the **🏷 Etiquetas** button opens the most-used panel with counts.
- Matched terms are **highlighted** in the results.

### 🎬 Convert a link into a video (PRD "Link to video")

The flow designed for the real case: you see the link in the app → you download the video yourself → you come back and press **"Agregar video"** (available in the inbox and the pending queue):

1. You pick the downloaded file (browser picker, filtered to video).
2. You **preview it instantly** (nothing is uploaded yet) with the original URL visible as "Origen". **"Quitar video"** returns to the link view with no side effects.
3. On confirm, the file is saved into the category folder (same collision rules: never overwrites) and the item **goes from link to video**, keeping the URL as its source — visible and clickable in the library.
4. If you do not add a video, the link flow continues exactly as before.

Notes: the original file stays where you downloaded it (the browser cannot move it; you can delete it yourself). If you cancel at any point before confirming, the link is left intact.

### Internal changes (v1.1)

- **Database:** new `DescripcionEtiquetasYConversionLinks` migration (applied automatically on startup): `Descripcion`, `DescripcionNormalizada`, `NombreNormalizado`, `UrlOrigen` columns on items; `Etiquetas` + `ItemEtiquetas` tables (N:M); and `CamposCategoria` + `ItemValoresCampo` (anticipated schema for phase 2 of the format PRD, **no UI yet**, on purpose).
- **No new libraries:** dictation uses the browser's native Web Speech API and the upload uses standard `FormData`/multipart.
- Requirements deliberately not implemented (Could/Won't priority in the PRDs): globally renaming/merging tags (RF-F08), detecting an already-classified file when converting (RF-L09), drag-and-drop (RF-L08, would need the extra @mantine/dropzone package), and images as a link attachment (RF-L10, Won't in v1).

> 🔤 The names in this section are the v1.1 ones. See the mapping table in [What's new in v1.10](#whats-new-in-v110--es--en-rename).

---

## What's new in v1.2

> Two new features on top of v1.1 (PRDs in `docs/prd/`). **What changed and why:** the same link arrived several times through different chats (repeated work in the inbox), and to save a link's video you had to download it by hand with another tool and attach it again — v1.2 removes both frictions.

### 🧹 Removing duplicate links (PRD "Duplicate links")

- **When adding links** (pasting or importing a .txt), the app **normalizes** each URL and drops repeats: within the same text, against your inbox/pending, and against what is already classified — including converted videos whose source was that link. The summary tells you how many were skipped and why, with an expandable list and a direct jump to the library for the already-classified ones.
- **What counts as a duplicate:** `HTTPS://WWW.Site.com/x/` = `https://site.com/x`, tracking parameters are ignored (`utm_*`, `fbclid`, `igsh`…, content ones like `?v=` are kept), and `youtu.be/ABC` = `youtube.com/watch?v=ABC`. Shorteners (bit.ly) are **not** resolved in v1 (it would require network access).
- **"🧹 Eliminar duplicados" button** on the Links page: cleans pre-existing duplicates keeping **the oldest** of each group, with prior confirmation and a summary. If the removed duplicate had a description or stars and the kept one did not, the data is **moved over** (nothing is lost). Decision taken: cleanup runs **only on demand**, never automatically.
- Uniqueness also lives **in the database** (`UrlNormalizada` column with a UNIQUE index): even if the logic failed, a duplicate cannot be inserted. On the first startup after updating, an automatic *backfill* computes the normalized URL of your existing links.

### ⬇ Download and save the link's video (PRD "Direct download")

The automatic complement to "Agregar video": the app now **downloads the video for you** using **yt-dlp** (the standard engine that supports hundreds of platforms).

1. On a link (inbox or pending), assign a **category** (mandatory — the button is disabled without one), and optionally stars/description.
2. Press **"⬇ Descargar y guardar"**: you will see the progress ("Descargando… 43%") and you can **cancel** at any time.
3. If the download succeeds, saving is automatic: the video lands in the category folder, the item becomes a **video** with the URL as its source, and inherits the stars and description.
4. If it fails, **nothing is saved**: you will see "Este link no contiene un video" or "No fue posible descargar el video" (with the reason: private/deleted, login required, the platform does not allow it, the connection failed), your classification stays on screen, and you can **Reintentar** (retry), **Agregar el video manualmente**, or classify it as a normal link.

**The feature's honesty (from the PRD itself):** some platforms block downloading and the success rate varies over time — that is why failure has clear exits back to the manual flow. Configurable limits in `appsettings.json` (`Descargas` section, `Downloads` since v1.10): max quality 1080p, max size 500 MB, no-progress timeout 60 s.

**The engine lives in `D:\Organizador\tools\`** (yt-dlp.exe, ffmpeg.exe, ffprobe.exe — decision: inside the project, without touching your system). If yt-dlp starts failing often, update it by downloading the latest version:

```powershell
Invoke-WebRequest "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe" -OutFile "D:\Organizador\tools\yt-dlp.exe"
```

If an executable is missing, the app warns on startup and the button stays disabled with the reason.

### Internal changes (v1.2)

- `UrlNormalizadaDuplicados` migration (applied automatically on startup) + idempotent backfill of normalized URLs.
- Downloads: **start + polling** pattern (one download at a time), `descargas_tmp/` temporary area cleaned on startup, and a cancellable yt-dlp process with an inactivity timeout.
- Deliberately not implemented (Could/Won't priorities): a tracking list configurable from the UI (RF-DUP09), a log of failed attempts (RF-D10) and batch downloading (RF-D11).

---

## What's new in v1.3

> One feature on top of v1.2 (PRD in `docs/prd/`). **What changed and why:** the app only knew the *added date* (when the link entered the app), which says nothing about how old the content is. Now it can fetch the **original publication date** (when that reel/video was uploaded to its platform).

### 📅 Link publication date

- **Per link (on demand):** a **"📅 Obtener fecha"** button in the pending queue and a 📅 icon in the library. The app queries the date with **yt-dlp** (without downloading the video) and, if the link is not a video, it tries the page's meta tags (Open Graph). The date is shown next to the item ("📅 publicado 24 abr 2005"), distinct from the classification date.
- **In a batch (catching up the inbox):** a **"📅 Actualizar fechas"** button on the Links page. It walks the links **that have not been queried yet** in the background, with a **pause between each one** so platforms do not block it, showing progress ("Procesando 34 de 210…") and **cancellable**. When done: "Listo: 180 con fecha, 22 sin fecha, 8 fallidos".
- **No blind retries:** a link whose platform gives no date is marked "checked" and is not tried again in the batch; the ones that **fail due to network** ARE left to retry.

**Requires internet** when querying (like the download and the dictation) and reuses the same yt-dlp from `tools/` — no new dependencies. Coverage is partial: many reels give their date via yt-dlp, some articles via Open Graph, and others simply do not expose it.

### Internal changes (v1.3)

- `FechaPublicacionLinks` migration (applied automatically): `FechaPublicacion` and `FechaPublicacionConsultada` columns on items.
- `IMetadataExtractor` port (Application) + a yt-dlp `--dump-single-json` implementation with an Open Graph fallback (Infrastructure). The batch reuses the singleton + polling pattern from the download, with a configurable throttle (`Descargas:ThrottleFechasMs`, 1500 ms by default) and cancellation that kills the running yt-dlp process.
- Deliberately not implemented (Could/Won't): storing the content's title/author (RF-FP10, an immediate v2 candidate — the same JSON already carries them) and opportunistic capture during download (RF-FP09).

---

## What's new in v1.4

> One PRD with two capabilities about the file lifecycle (PRD in `docs/prd/`). **What changed and why:** (A) the inbox was only scanned at its top level, so a video inside a subfolder was invisible; (B) "Delete" sent files to the Windows Recycle Bin, which mixes your discards with the whole system — now there is an app-owned discard queue that you control.

### 📂 Recursive inbox scanning

- Scanning now walks **every subfolder of the inbox, at any depth**: nothing stays invisible for being nested (by chat, by date, by unzipping a .zip).
- When you classify (or delete) a nested file, if its source subfolder **is left empty it is removed**, and it keeps climbing the tree removing empty ones — **never** a folder with content, **never** the inbox root. The inbox keeps itself clean.
- Configuration safeguard: the organized folder **cannot be inside the inbox** (the recursive scan would re-read it); if you try, the app rejects it with a clear message. Same with the "Para eliminar" folder: it is excluded from the scan.

### 🗑 App-owned trash ("Para eliminar")

- **Deleting a video/image no longer goes to the Windows Recycle Bin:** it is **moved** to the "Para eliminar" folder (default `{organized}\_Para eliminar\`, configurable in Settings), with the same anti-collision rules as always. The file stays there **until you delete it** — the app never deletes permanently.
- In **Configuración** there is a "🗑 Para eliminar" card with: how many files await deletion, **"Abrir en el Explorador"** (to delete them by hand) and **"Vaciar → Papelera de Windows"** (sends everything to the system Recycle Bin at once, as a safety net — still recoverable).
- **Links** have no file: deleting them only removes their record, as always.

### Internal changes (v1.4)

- `RutaParaEliminar` migration (applied automatically): a new column on the settings.
- `ListarArchivos` goes from `TopDirectoryOnly` to `AllDirectories`; a new `LimpiarCarpetasVacias(carpeta, raiz)` with a double safeguard (checks emptiness + `Directory.Delete` without recursive throws if there is content); `EliminarAsync` uses `MoverArchivo` towards the app-owned trash. `EnviarAPapelera` (Microsoft.VisualBasic) is kept for the "Vaciar" button.
- The empty-folder cleanup runs **after** the DB is confirmed, so that a rollback (moving the file back) still has its folder.

---

## What's new in v1.5

> PRD "Workspaces" (in `docs/prd/`). **What changed and why:** you wanted to use the same features with **other videos and other data**. Before, the app had ONE library pinned in `appsettings.json`; now you can have several, each completely isolated, and pick it on the way in.

### 🗂 Workspaces

**A workspace = one `.db` file + its folders (inbox/organized/to-delete) + its categories, tags and user.** Nothing is shared between workspaces except the app and `tools/`.

- **The entry flow:** at **login**, above the credentials, you pick the **workspace** (or create a new one with the ＋ button, giving it just a name). Picking it activates its DB instantly; then you enter **that workspace's credentials** and go in. The button makes it explicit: "Entrar a *Trabajo*".
- **A new workspace:** the app creates its DB by itself (`espacios/<name>.db`, with all the migrations), asks you to **register** (each workspace has its own user) and to configure **its** paths — the usual first-run flow.
- **Inside the app:** the active workspace is always visible in the top bar (a coloured badge if it is not "Personal") and in the tab title. From its menu you can **switch workspace** (it takes you to the target's login), **create**, **rename** and **remove from the list** — removing **never** deletes the `.db` or the folders.
- **Safeguards:** you cannot switch workspace with a **download or dates batch in progress**; and if you configure a folder that **another workspace already uses**, the app warns you naming the owner, suggests creating another one (e.g. `...\Inbox-Trabajo`) and only continues if you confirm (`.organizador-espacio` marker inside each folder).
- **Sessions that do not cross:** the JWT token is tied to its workspace (a claim); a "Personal" token does not work in "Trabajo" — when you switch, you always go through the target's login.

### Internal changes (v1.5)

- **Dynamic connection:** the `DbContext` no longer pins its connection at startup; it resolves it **on every request** from the `espacios.json` registry (managed by the app, seeded with "Personal" → your current DB on first run: **full backwards compatibility**). Activating a workspace migrates its DB and runs the idempotent backfills, like a startup.
- **No EF migration:** the workspace registry is *application* state (JSON), not business state (DB) — it could not live in the DB because it is what decides WHICH DB to use.
- Switching workspace releases the SQLite connection pools (so you can delete a removed workspace's `.db` by hand).
- `ConnectionStrings:Default` in `appsettings.json` becomes only the **seed** for the first run.

---

## What's new in v1.6 — performance fix

> **The problem (reported by the user):** typing in the inbox's description field felt slow, key by key — no dictation, just typing.

**The cause** was not the field, but what was being redrawn around it. In React, changing a piece of state re-renders the whole component that holds it; the description text is state of the inbox page, and that page drew a **navigation strip with one button per EACH inbox item** at the bottom. With the ~5 items of the tests it was imperceptible; with the **~2,000 real items**, every keystroke redrew ~2,000 buttons. A classic bug that only shows up with real volume.

**The fix** (presentation only, zero logic or data changes, in [InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx)):
1. **`React.memo` on the strip:** it is now a component that only re-renders if the items or the index change — which they do not while you type. Typing no longer touches it.
2. **Render window:** the strip draws only ~25 buttons around the current item, with "… +N" buttons at the ends that jump 25 at a time (nobody navigated by scrolling 2,000 chips; the page also loads lighter).

**Verified with the real inbox (2,027 items):** the page went from ~2,040 buttons in the DOM to **22**, and simulated typing measured **~12 ms per keystroke** (smooth: below the 16 ms of a screen frame). Hashtag highlighting, dictation and all the logic were left intact. The concept is explained in [CONCEPTOS.md §38](CONCEPTOS.md).

---

## What's new in v1.7 — fix: classifying while the video plays

> **The problem (reported by the user):** with an inbox video playing in the viewer, pressing **Clasificar** failed with *"el archivo está en uso o bloqueado"* — which made the core flow unusable (watching the video and classifying it is exactly the PRD's use case).

**The cause was a self-lock:** the thing "using" the file was **the app itself**. To play the video, the backend streams it to the browser with an open stream over the file, and that stream was opened (via ASP.NET's `PhysicalFile`) **without sharing the rename permission** (`FileShare.Delete`). On Windows, moving a file with open handles is only allowed if those handles share it — so the classification's `File.Move` collided with the app's own streaming. The error message worked perfectly; we were the ones locking it.

**The fix** ([MediaController.cs](backend/MediaOrganizer.API/Controllers/MediaController.cs), a single file): open the streaming `FileStream` explicitly with `FileShare.ReadWrite | FileShare.Delete` and serve it with `File(stream, ..., enableRangeProcessing: true)`. Result verified live:

- Classifying **while the video plays** now works: the file moves into its category folder…
- …and the open stream **keeps playing without cutting off** (on Windows, the open handle "follows" the renamed file).
- Range requests (seeking inside the video) are preserved intact, and the same fix covers **Delete** while previewing.
- The "file in use" message still exists for legitimate **external** locks (e.g. the video open in VLC), which is what PRD 8.4 wanted to cover.

The concept (handles and `FileShare` on Windows) is explained in [CONCEPTOS.md §39](CONCEPTOS.md).

---

## What's new in v1.8 — category icons and quick classify

> PRD "Categories as icons + quick classify" (in `docs/prd/`). **What changed and why:** the category combobox forced you to open, search, select and then press Classify — too many steps for a fast review flow. Now categories are fixed buttons with an icon, and videos that only need a category are classified in one click.

### 🎨 Categories with an emoji

- Each category has its **own emoji**, chosen with a picker when creating/editing on the **Categorías** page (a palette of common emojis + "no icon"). Default 📁.
- The emoji is used in the category list and, above all, in the **buttons of the classify panel**.

### 🔘 Icon buttons instead of a combobox

- The classify panel shows the categories as **buttons (emoji + name)** instead of a dropdown — you recognize them at a glance and in a stable position.
- **Order:** alphabetical by default (stable position = muscle memory when classifying fast), with an **A-Z / Más usadas** control to change it. The preference is remembered. ("Last used" was deliberately ruled out: it would move the buttons under your fingers.)
- **Normal mode:** clicking a category leaves it selected until you press **Clasificar** (same as before, only the presentation changes).

### ⚡ Quick classify

- A **"⚡ Clasificación rápida"** toggle in the classify panel.
- **It can only be enabled when there is a video on screen** (disabled with a tooltip for images/links). Its state is remembered.
- **With the toggle on and a video:** tapping a category **classifies it instantly** (moves the file and advances to the next) without asking for stars or a description — one click per video. If you set stars/description beforehand, they are saved anyway.
- **If the item is not a video** (image/link): quick mode does not apply; the normal flow is used (select + Clasificar).

### Internal changes (v1.8)

- `IconoCategoria` migration (applied automatically): an `Icono` column on categories.
- `CategoriaDto`/`CrearCategoriaRequest`/`RenombrarCategoriaRequest` carry the emoji; the category PUT edits the name **and** the icon at once.
- "Más usadas" uses the count each category already returned — no new backend. The UI preferences (quick toggle + order) live in `localStorage`, not in the DB (they are interface concerns). Quick classify uses the same endpoint as always; only *when* it fires changes (on tapping the category).
- An in-house emoji picker (curated palette), no new library.

---

## What's new in v1.9 — inbox layout: categories below the video

> A presentation adjustment on top of v1.8 (requested by the user), zero logic or data changes, all in [InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx).

- **The categories moved to a horizontal strip BELOW the video** (together with the ⚡ toggle and the A-Z/Más usadas order control). It optimizes the eye→mouse trip: you see the content and tap the category right underneath. The strip uses `wrap`, so the buttons **arrange themselves to the screen width** (and on narrow screens the grid already stacked the columns).
- **With quick mode on, the 🗑 Eliminar button also appears next to the video**: the full review cycle (classify with one tap or discard) happens without travelling to the panel. In normal mode, Eliminar stays in the right panel (it is not duplicated).
- The right panel is now lighter: stars, description and the normal flow's actions.

---

## What's new in v1.10 — ES → EN rename

> A **cross-cutting** change: the code, the database schema and the HTTP contract move to English. Zero new features and zero behaviour changes. As a user, the only thing you will notice is that **you have to log in again**.

### The convention adopted

| What | Language |
|---|---|
| Code: types, members, variables, file names, HTTP routes, DB schema | **English** |
| Educational comments | **Spanish** |
| Interface text | **Spanish** |
| Documentation | **bilingual** (`.md` / `.en.md`) |

**Proper nouns are not translated:** `Organizador`/`MediaOrganizer` (the product), `organizador.db`, `espacios.json`, the `_Para eliminar` folder and the `.organizador-espacio` marker (they already exist on your disk), and the `organizador_token`/`organizador_email` localStorage keys.

### Mapping (to read the earlier "What's new" sections)

The **What's new v1.1 … v1.9** sections are the historical record and **keep the names of their time** on purpose. This table translates them:

| Before | Now |
|---|---|
| Tables `Usuarios`, `Categorias`, `Configuraciones`, `Etiquetas`, `ItemEtiquetas`, `CamposCategoria`, `ItemValoresCampo` | `Users`, `Categories`, `Settings`, `Tags`, `ItemTags`, `CategoryFields`, `ItemFieldValues` (`Items` did not change) |
| Columns `Tipo`, `Nombre`, `Estado`, `Estrellas`, `RutaActual`, `CategoriaId` | `Type`, `Name`, `Status`, `Stars`, `CurrentPath`, `CategoryId` |
| `Descripcion`, `DescripcionNormalizada`, `NombreNormalizado`, `UrlOrigen`, `UrlNormalizada` | `Description`, `NormalizedDescription`, `NormalizedName`, `SourceUrl`, `NormalizedUrl` |
| `FechaIngreso`, `FechaClasificacion`, `FechaPublicacion`, `FechaPublicacionConsultada` | `AddedAt`, `ClassifiedAt`, `PublishedAt`, `PublishedAtChecked` |
| `RutaInbox`, `RutaOrganizado`, `RutaParaEliminar` | `InboxPath`, `OrganizedPath`, `ToDeletePath` |
| Routes `api/categorias`, `api/biblioteca`, `api/configuracion`, `api/etiquetas`, `api/espacios`, `api/descargas`, `api/fechas`, `api/papelera` | `api/categories`, `api/library`, `api/settings`, `api/tags`, `api/workspaces`, `api/downloads`, `api/dates`, `api/trash` |
| Values `"imagen"`, `"archivo"`, `"pendiente"`, `"clasificado"`, `"faltante"` | `"image"`, `"file"`, `"pending"`, `"classified"`, `"missing"` |

### What was done

- **`RenombradoEsquemaIngles` migration**, written **by hand**: `RenameTable`/`RenameColumn` instead of EF's automatic scaffolding, which generated `DropTable`+`CreateTable` and would have **deleted the 15,151 real items**. It also includes data SQL, because the enums are stored as text.
- **HTTP contract** fully in English: routes, properties and **values** (`phase: "downloading"`, `status: "fetched"`, `reason: "batch"`…).
- **JWT claim** `espacio` → `workspace`, and localStorage keys `clasif_*` → `classify_*`. That is why you have to log in again.
- **`appsettings.json`**: `Descargas` section → `Downloads`. Along the way `Jwt.ExpiracionHoras` was fixed — it no longer bound to `ExpirationHours` and silently fell back to the default.
- **Frontend** in full, including file and folder names (`biblioteca/` → `library/`…).

### If you are upgrading from an earlier version

1. **Back up your `.db` files first** (copying them is enough).
2. Start the app: the migration is applied automatically to the active workspace's DB.
3. **Activate each of your other workspaces** once, so they get migrated too.
4. Log in again.

> ⚠️ If you need to roll back with `git`, **restore the `.db` files from the backup too**: the schema is already in English and the older code expects Spanish columns.

---

## What's new v1.11 — link previews and viewer layout

> **No migration and no changes to your data.** Nothing to do when updating: just start the app.

### See what a link is about without opening it

When you reach a link in the inbox, the app queries it by itself and shows you **thumbnail, title, duration and channel**, plus an availability badge:

| | What it means |
|---|---|
| ✅ **Available** | The content responds |
| ⛔ **Unavailable: private or deleted** | The link is dead |
| ⛔ **Login required** | It exists, but the site wants a session (the norm on Facebook and Instagram without a login) |
| ❓ **Could not determine** | It could not be established. **When in doubt the app does not opine**: open it yourself and decide |

- **The first query for each link takes 2–5 seconds**; coming back to the same link is instant (it is remembered while the app stays open).
- **You can classify without waiting**: picking a category, setting stars and saving all work even while the preview is loading or failing.
- If it fails, **🔄 Retry** appears; there is also **🔄 Refresh** to re-query one you already saw.
- **The app never deletes anything**, not even when a link comes back ⛔: you decide.
- The thumbnail is shown **straight from the site**; nothing is downloaded or stored on your disk.

> **About Facebook and Instagram:** without a session they will almost always say "login required". **That is expected**, not a failure: the badge tells you and you open the link by hand. YouTube and TikTok do work well.

### The Delete button, now on top

**🗑 Delete moved to a bar above the video, image or link**, instead of sitting at the bottom of the right-hand panel. It is in the same place for all three types and in quick-classify mode too, and it **does not shift the video** when it appears. It still does exactly what it did before: move to `_Para eliminar`, never delete permanently.

For links, that same bar shows the **publication date** ("📅 Publicado: 25 oct 2009") when known, or "Fecha no disponible" if it was already checked without success. If it has not been checked yet, it shows nothing.

---

## 8. Troubleshooting

| Symptom | Likely cause / fix |
|---|---|
| The frontend says "No se pudo conectar con el servidor" | The backend is not running on port 5058. Start it first. |
| 401 on everything after a while | The JWT token expired (8 h). Log in again. |
| 401 right after setting the JWT key | Expected: tokens signed with the previous key stop being valid. Log in again. |
| 401 right after updating to v1.10 | Expected: the token's claim changed. Log in again. |
| "Aún no configuraste las rutas…" | Go to **Configuración** and save both paths. |
| I cannot delete a category | It has classified items; reclassify them first (v1 rule). |
| I changed an entity and startup fails | Generate a new migration (section 3) and restart. |
| I want to reset everything | Delete `backend\MediaOrganizer.API\organizador.db` (files already organized are NOT touched). |
| A link preview is slow or does not appear | Normal the first time (2–5 s). If it fails, use 🔄 Retry. You can classify without waiting for it. |
| All my Facebook links say "login required" | Expected: without a session, Facebook does not let the app see the content. Open them by hand. |
| The preview shows no thumbnail or title | The site does not publish them. If the badge says ✅, the link is alive anyway. |
