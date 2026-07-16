# 📸 SYSTEM STATE — Personal Media Organizer

> **What this document is.** The *snapshot*: a picture of what EXISTS in the
> system today. It is the document handed to a PRD-generating chat so it can
> propose the next phase without re-proposing what is already built.
>
> **It is REWRITTEN in full every phase** (it is not additive). If what you read
> here disagrees with the code, the code wins and this file is in debt.
>
> **Version:** v1.10 · **Updated:** 2026-07-16 · **Status:** working
>
> 🇪🇸 Versión en español: [ESTADO-DEL-SISTEMA.md](ESTADO-DEL-SISTEMA.md)

---

## 1. What the application does

A **local** app (single user, on their own PC) for sorting the material that
piles up in WhatsApp and social media: videos, images and links. The core flow
is emptying an *inbox* one item at a time — look at the content, assign a
mandatory category and optional stars — so the file is **physically moved** into
that category's folder.

**Guiding principle:** the files belong to the user. The app never deletes
anything permanently and never overwrites an existing file.

---

## 2. Current state at a glance

| | |
|---|---|
| **Version** | v1.10 (ES→EN rename complete) |
| **Status** | Working, in real use |
| **Backend** | 102 `.cs` files, ~8,400 lines |
| **Frontend** | 36 `.ts`/`.tsx` files, ~3,700 lines |
| **EF migrations** | 8 |
| **Automated tests** | ❌ none (see §8) |
| **Real data** | 2 workspaces: **Personal** (2,028 items) and **videos** (13,123) |

---

## 3. Actual stack (versions verified today)

**Backend — .NET, Clean Architecture in 4 layers**
`Domain` → `Application` → `Infrastructure` → `API`. Dependencies always point
inwards.

- Installed SDK: **.NET 10.0.203**. The projects target **net8.0**;
  `Infrastructure` and `API` are `net8.0-windows` + `UseWindowsForms` (for the
  Windows Recycle Bin). Since no .NET 8 runtime is installed, they run with
  `RollForward=LatestMajor`.
- EF Core **8.0.11** + SQLite · FluentValidation **11.9.2** ·
  JwtBearer **8.0.11** · Swashbuckle **6.9.0**

**Frontend — React + Vite + TypeScript**
- React **19.2** · Vite **8.1** · TypeScript **6.0** · Mantine **8.3** ·
  axios **1.18** · react-router-dom **7.18** · Node **24.16**
- Feature-folder architecture. Port **5173 is fixed** (the backend's CORS
  requires it; the Vite proxy was ruled out).

---

## 4. Language conventions (v1.10 — important)

| What | Language |
|---|---|
| Code: types, members, variables, file names, HTTP routes, DB schema | **English** |
| Educational comments | **Spanish** |
| User interface text | **Spanish** |
| Documentation | **bilingual** (`.md` Spanish / `.en.md` English) |

**Proper nouns that are NOT translated:** `Organizador`/`MediaOrganizer` (the
product), `organizador.db`, `espacios.json`, the `_Para eliminar` folder and the
`.organizador-espacio` marker (they exist on the user's disk), and the
`organizador_token`/`organizador_email` localStorage keys.

---

## 5. Data model (actual schema)

Tables: `Users`, `Categories`, `Items`, `Settings`, `Tags`, `ItemTags`,
`CategoryFields`, `ItemFieldValues`.

> ⚠️ `MediaItem`'s table is called **`Items`**, not `MediaItems`: EF takes the
> name from the `DbSet`, not from the type.

**`Items`** (the central entity) — `Id`, `Type`, `Name`, `CurrentPath`, `Url`,
`CategoryId`, `Stars`, `Status`, `AddedAt`, `ClassifiedAt`, `Description`,
`NormalizedDescription`, `NormalizedName`, `SourceUrl`, `NormalizedUrl`,
`PublishedAt`, `PublishedAtChecked`.

**Enums, persisted as TEXT** (`HasConversion<string>`: the *member name* is
stored, not a number):
- `ItemType`: `Video` · `Image` · `Link` · `File`
- `ItemStatus`: `Inbox` · `Pending` · `Classified` · `Missing`

**Indexes:** `IX_Items_Status`, `IX_Items_CategoryId`, `IX_Items_NormalizedName`,
`IX_Items_NormalizedUrl` (UNIQUE — the safety net against duplicate links),
`IX_Users_Email` (UNIQUE), `IX_Categories_Name` (UNIQUE), `IX_Tags_Name` (UNIQUE).

**Normalized "shadow" columns** (`NormalizedName`, `NormalizedDescription`):
SQLite cannot strip accents in SQL, so they are stored pre-normalized and the
`DbContext` maintains them on save — no service can forget to.

**`CategoryFields` / `ItemFieldValues`**: schema for *phase 2* of the hybrid
format PRD. The tables exist but there is **no UI and no logic**; this is
intentional.

---

## 6. HTTP contract (fully English as of v1.10)

**Routes:** `api/auth` · `api/categories` · `api/inbox` · `api/items` ·
`api/library` · `api/links` · `api/tags` · `api/settings` · `api/media` ·
`api/downloads` · `api/dates` · `api/trash` · `api/workspaces`

**Enum values in JSON** (lowercase): `type`: `video|image|link|file` ·
`status`: `inbox|pending|classified|missing`

**Other contract values:**
- `DownloadStatusDto.phase`: `downloading` · `saving` · `success` · `error`
- `DatesUpdateStatusDto.phase`: `processing` · `completed` · `cancelled`
- `PublishedDateResultDto.status`: `fetched` · `no_date` · `failed`
- `SkippedLinkDto.reason`: `inbox` · `pending` · `classified` · `batch`
- `DownloadStatusDto.errorType`: `DownloadErrorType` member names (`NotAVideo`,
  `PrivateOrDeleted`, `LoginRequired`, `NotAllowed`, `Network`, `SizeExceeded`,
  `Unknown`)

**Auth:** JWT Bearer. The token carries a **`workspace`** claim: a token from one
workspace is rejected (401) in another. `api/media` accepts the token via query
string (`?access_token=`) because `<video>`/`<img>` tags cannot send headers.

`api/workspaces` is **`[AllowAnonymous]`** on purpose: login needs to list and
activate workspaces before a token exists.

---

## 7. Features built (v1.0 → v1.10)

| Version | What it adds |
|---|---|
| v1.0 | Inbox, classify, categories with a physical folder, library, links, JWT auth |
| v1.1 | Description with #hashtags + voice dictation; search; convert link→video |
| v1.2 | Duplicate links (normalized URL + UNIQUE index); direct download via yt-dlp |
| v1.3 | Link publication date (yt-dlp metadata + Open Graph) |
| v1.4 | Recursive inbox; own "to delete" folder instead of the Windows Recycle Bin |
| v1.5 | Workspaces: several libraries, each with its own `.db` |
| v1.6 | Inbox performance fix (React.memo + render window) |
| v1.7 | Fix: classify while the video is playing |
| v1.8 | Per-category icons and quick-classify mode |
| v1.9 | Inbox layout: categories below the video |
| **v1.10** | **ES→EN rename: code, DB schema and HTTP contract** |

---

## 8. Known limits and technical debt

- **No automated tests.** Verification is manual: run the API and use the app in
  the browser. It has been effective (every recorded bug appeared while running,
  none while compiling), but it does not protect against regressions.
- **Performance at 13k items unmeasured.** The v1.6 fix was measured with ~2,000.
  In Personal (1,999 items) `GET /api/inbox` answers in **20 ms / 825 KB**. To
  measure the "videos" workspace (13,123) its credentials are needed.
- **Two `dotnet ef` versions coexist**: the local manifest
  (`backend/dotnet-tools.json`) pins **8.0.11**, but there is a global
  `dotnet ef` **10.0.10** on the PATH. Both work against EF Core 8; it is just
  worth knowing which one is being used when generating migrations.
- **Hybrid format phase 2** (`CategoryFields`/`ItemFieldValues`): schema with no
  use.
- **Bilingual docs = two copies of every document.** A risk knowingly accepted in
  v1.10; the methodology itself warns that copies drift apart. Touching a `.md`
  means touching its `.en.md`.
- **URL shorteners are not resolved** when detecting duplicates (it would require
  network access).

---

## 9. Environment data and safety

- Workspaces: **Personal** → `D:\Medios\` · **videos** → `D:\Videos\`
- The DBs and `espacios.json` are in `.gitignore`: **user data never enters the
  repository**. Backup means copying the files.
- Backup taken before the v1.10 migration: `_backups/2026-07-16_1124/`.
- `tools/` (yt-dlp.exe, ffmpeg.exe) is not versioned either: it is re-downloaded.

---

## 10. What's next (undecided)

Natural candidates, in apparent order of value:
1. **Measure and fix performance with 13k items** — the only known risk against
   real data.
2. **Automated tests** for the pure functions (`UrlNormalizer`, `TextNormalizer`,
   `HashtagExtractor`, `SupportedFormats`): they are pure, I/O-free, and today
   have no safety net.
3. **Hybrid format phase 2**: give the per-category fields a UI.
