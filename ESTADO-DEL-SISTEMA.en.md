# 📸 SYSTEM STATE — Personal Media Organizer

> **What this document is.** The *snapshot*: a picture of what EXISTS in the
> system today. It is the document handed to a PRD-generating chat so it can
> propose the next phase without re-proposing what is already built.
>
> **It is REWRITTEN in full every phase** (it is not additive). If what you read
> here disagrees with the code, the code wins and this file is in debt.
>
> **Version:** v1.11 + publication prep · **Updated:** 2026-12-18 · **Status:** working, public repository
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
| **Version** | v1.11 (link previews + viewer layout) + publication prep (Dec 2026) |
| **Status** | Working, in real use |
| **Backend** | 108 `.cs` files, ~8,900 lines |
| **Frontend** | 40 `.ts`/`.tsx` files, ~4,000 lines |
| **EF migrations** | 7 (neither v1.11 nor the publication added any: the schema did not change) |
| **Automated tests** | ✅ 54 unit tests (xUnit) of the pure policy, in `backend/MediaOrganizer.Tests` · CI on GitHub Actions |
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
  JwtBearer **8.0.11** · Swashbuckle **6.9.0** · SQLitePCLRaw **2.1.14** (pinned by hand, see §9)
- Tests: xUnit **2.9.3** · Microsoft.NET.Test.Sdk **17.14.1** (`net8.0` project with `RollForward=LatestMajor`)

**Frontend — React + Vite + TypeScript**
- React **19.2** · Vite **8.4** · TypeScript **6.0** · Mantine **8.3** ·
  axios **1.22** · react-router-dom **7.18** · Node **24.24**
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
- `LinkPreviewDto.availability`: `available` · `unavailable` · `login_required` ·
  `unknown` (v1.11)
- `LinkPreviewDto.source`: `ytdlp` · `opengraph` · `none` (v1.11)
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
| v1.10 | ES→EN rename: code, DB schema and HTTP contract |
| **v1.11** | **Automatic link previews + "Delete" and date above the viewer** |

### What v1.11 adds, in detail

**Link previews without opening them** (`GET api/links/{id}/preview`). When a
link is shown in the inbox the preview is requested automatically and returns
thumbnail, title, duration, channel and an availability badge: ✅ available ·
⛔ unavailable (private/deleted) · ⛔ login required · ❓ unknown.

- **yt-dlp as the primary source** (`--dump-json`, no download) with an **Open
  Graph fallback** when the link is not a video. It reuses the yt-dlp of v1.2
  and the meta-tag reader of v1.3; no new library was added.
- **Nothing is persisted**: metadata is cached **in memory** keyed by
  `NormalizedUrl` (24 h or the process lifetime). The DB schema **did not
  change** — v1.11 has no migrations.
- The thumbnail is **remote**: the `<img>` points at the site, nothing is
  downloaded.
- The preview **never blocks classification**.

**Item header bar above the viewer.** "Delete" moved to a single bar above the
player/viewer, identical for video, image and link, and in quick mode too. For
links it also shows the publication date ("📅 Publicado: 25 oct 2009", or
"Fecha no disponible" once it has been checked without success).

New files: `LinkPreviewMapper` and `YtDlpErrorClassifier` (pure policy,
Application), `ILinkPreviewFetcher`, `LinkPreviewService`, `LinkPreviewFetcher`,
`CachedLinkPreviewFetcher`, `OpenGraphReader` (Infrastructure), plus
`ItemHeaderBar`, `LinkPreviewPanel`, `useLinkPreview` and `linkPreviewService`
on the frontend.

### Publication prep (December 2026)

No new features and no schema changes. What changed to make the repository
public as a portfolio:

- **New portfolio README.** The previous technical README became
  [GUIA-TECNICA.en.md](GUIA-TECNICA.en.md), with its Git history intact.
- **JWT key out of the repo:** `appsettings.json` carries a placeholder and the
  real key lives in *user secrets* (`UserSecretsId` in the API `.csproj`). If the
  app starts with the placeholder, it warns in the log.
- **Tests and CI:** `MediaOrganizer.Tests` project (xUnit, 54 tests) and
  `.github/workflows/ci.yml` (backend on Windows, frontend on Linux).
- **Security:** yt-dlp receives its arguments through `ArgumentList` plus `--` in
  the three places that launch it; category names reject `.`, `..` and a trailing
  dot or space (`CategoryFolderName.IsSafe`). Details in §9.
- **Dependencies:** `npm audit fix` (axios, follow-redirects, nanoid and postcss:
  0 vulnerabilities) and SQLitePCLRaw pinned to 2.1.14.
- **Minor:** `TrashController.Empty` became `EmptyTrash` (the route is still
  `POST api/trash/empty`), the unused Vite template leftovers (images, icons and its README) were deleted and a
  `LICENSE` was added (all rights reserved).

---

## 8. Known limits and technical debt

- **Tests only cover the pure policy.** Services, disk access and the frontend
  are still verified by hand: run the API and use the app in the browser. It has
  been effective (every recorded bug appeared while running, none while
  compiling), but those parts have no net against regressions.
- **Open registration and workspace endpoints without a session.** Anyone who
  reaches the API can register and see the active workspace's library, and list,
  create or activate workspaces. Acceptable because the API only listens on
  `localhost`; exposing it on a network requires changing this first.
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
- **v1.11 — Login-wall detection is a heuristic.** Facebook and Instagram answer
  **HTTP 200** while serving their "log in" screen, so the status code is not
  enough and the page title has to be inspected
  (`LinkPreviewMapper.LooksLikeLoginWall`). If they change that wording, those
  links will show as ✅ again until the new phrase is added to the list.
- **v1.11 — The first preview of a link takes 2–5 s** (the second is instant,
  from the cache). That is the cost of really asking the site; if it becomes
  annoying in real use, switching to on-demand means removing the automatic
  trigger in `useLinkPreview`'s `useEffect` and keeping the button.
- **v1.11 — Success rate on Facebook/Instagram: low, and expected.** Without a
  session they return the login wall; the badge says so and the user opens the
  link manually. This is the designed behaviour, not a failure. Most of the
  Personal inbox (2,002 links) comes from these two platforms, so the most
  frequent badge will be ⛔ "login required".

---

## 9. Environment data and safety

- Workspaces: **Personal** → `D:\Medios\` · **videos** → `D:\Videos\`
- The DBs and `espacios.json` are in `.gitignore`: **user data never enters the
  repository**. Backup means copying the files.
- Backup taken before the v1.10 migration: `_backups/2026-07-16_1124/`.
- `tools/` (yt-dlp.exe, ffmpeg.exe) is not versioned either: it is re-downloaded.
- **Public repository** (Dec 2026): what gets published is an **export copy**
  with rewritten history (without the old JWT key and with the GitHub noreply
  email), generated by `scripts/exportar-portafolio.ps1`. This working repo is
  never pushed: a `pre-push` hook blocks it.
- **JWT key:** in *user secrets* (`dotnet user-secrets list` in
  `backend/MediaOrganizer.API`). The one in `appsettings.json` is public and only a sample.
- **External processes:** yt-dlp arguments go one by one in `ArgumentList`, plus
  `--` before the URL. They used to be built into a single quoted string, and a
  URL with quotes could close its own and inject options such as `--exec`. It was
  not exploitable because the URL-extraction regex already excludes quotes and
  spaces, but that protection lived in another layer.
- **Category names = folders:** besides Windows' invalid characters, `.` and `..`
  are rejected (path traversal: `..` pointed to the parent of the organized
  folder), and so is a trailing dot or space, which Windows trims.
- **Reviewed and correct:** `GET api/media/{id}` serves the path stored in the DB,
  not one coming from the request; file upload uses `Path.GetFileName` and
  `FileMode.CreateNew` (never overwrites); workspace names become a slug of
  letters, digits and dashes.

---

## 10. What's next (undecided)

Natural candidates, in apparent order of value:
1. **Measure and fix performance with 13k items** — the only known risk against
   real data.
2. **Extend the tests** beyond the pure policy: Application services with fake
   repositories (classify, deduplicate, workspaces) and the frontend. The pure
   policy has been covered since Dec 2026.
3. **Validate automatic previews in real use** — the only way to know whether
   the 2–5 s per link is annoying is to use the inbox for a few days. The
   switch to on-demand is already planned and small.
4. **Hybrid format phase 2**: give the per-category fields a UI.
