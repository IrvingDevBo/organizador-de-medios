# 📁 Media Organizer

[![CI](https://github.com/IrvingDevBo/organizador-de-medios/actions/workflows/ci.yml/badge.svg)](https://github.com/IrvingDevBo/organizador-de-medios/actions/workflows/ci.yml)

> 🇪🇸 Versión en español: [README.md](README.md)

**A local web app for sorting the videos, images and links that pile up on your phone** (mostly the ones that arrive through WhatsApp). You review an *inbox* folder item by item, pick a category, stars and a description with #hashtags, and the app **moves the file into its category folder** and stores the metadata in SQLite.

I built it for myself and I really use it: today it organizes more than 15,000 videos, images and links. It is also how I practice **working with AI agents in a disciplined way**: I decide what gets built, review and approve; the agent writes the code under written rules.

> © 2026 Irving Coronel. All rights reserved.
> Code published **only as a portfolio sample**: you may read and review it, but not copy, redistribute or use it commercially without permission. See [`LICENSE`](LICENSE).

---

## What it does

- **Classification inbox:** scans your folder (subfolders included) and shows each video, image or link in its viewer. One click on a category and the file moves to its folder; with *quick classification*, a single tap.
- **WhatsApp links:** paste text or import a chat's exported `.txt`, and the app extracts the URLs. It **drops duplicates** even when they come in another shape (`youtu.be/x` = `youtube.com/watch?v=x`, no `utm_*`, no `www.`).
- **Preview and download:** shows the title, thumbnail and whether the link is still alive without opening it, and can **download the video** and save it already classified (with [yt-dlp](https://github.com/yt-dlp/yt-dlp)).
- **Searchable library:** filter by category, stars, type and #tags, with live search that ignores accents ("salteñas" finds "Saltenas").
- **Voice dictation** for descriptions, and **workspaces**: several independent libraries, each with its own database.
- **It never deletes anything on its own:** "Delete" moves the file to a *Para eliminar* (to delete) folder that you empty whenever you want.

| Inbox: classifying a link with its preview | Library: stars, description and tags |
|---|---|
| ![Inbox showing the preview of a Wikipedia link and the category buttons with emoji](docs/capturas/inbox.png) | ![Library with four classified items, with stars and hashtags](docs/capturas/biblioteca.png) |

*Screenshots with sample data, in an isolated workspace. The interface is in Spanish.*

## How it is built

| | |
|---|---|
| **Backend** | .NET 8 · ASP.NET Core Web API · Clean Architecture (Domain → Application → Infrastructure → API) · EF Core + SQLite (7 migrations) · JWT · FluentValidation · Swagger |
| **Frontend** | React 19 · TypeScript · Vite · Mantine · *feature* folders (page → hook → service → HTTP client) |
| **External processes** | yt-dlp and ffmpeg, launched as processes with each argument escaped separately |
| **Tests** | 54 unit tests (xUnit) over the pure policy; CI on GitHub Actions |
| **Documentation** | bilingual (Spanish and English): [concepts](CONCEPTOS.en.md) explained in more than 40 sections and [architecture](ARQUITECTURA.en.md) with 16 Mermaid diagrams |

One design rule runs through the whole backend: **pure policy is kept apart from input/output mechanics.** `UrlNormalizer`, `HashtagExtractor`, `TextNormalizer`, `YtDlpErrorClassifier` and `LinkPreviewMapper` touch no disk, network or database: they take a value and return a verdict. That is why they can be tested without starting anything, and it is exactly what the tests cover.

## Real problems I solved

None of these showed up while compiling: all of them came from using the app with real data.

**The app was locking itself (v1.7).** Classifying a video while it was playing failed with "the file is in use". The one using it was the app itself: the *stream* feeding the player opened the file without sharing the rename permission, and Windows will not move a file in that state. The fix was opening the stream with `FileShare.Delete`. Now the file moves to its folder and the video **keeps playing without a cut**. → [`MediaController.cs`](backend/MediaOrganizer.API/Controllers/MediaController.cs)

**Typing was slow with 2,000 items (v1.6).** Each keystroke in the description redrew one button per inbox item: about 2,000. With the 5 test items it was unnoticeable. I fixed it with `React.memo` and by drawing only the ~25 nearby buttons: the DOM went from ~2,040 buttons to 22, and each keystroke to ~12 ms (under the 16 ms of a screen frame). → [`InboxPage.tsx`](frontend/src/features/inbox/InboxPage.tsx)

**Moving everything to English without losing a single record (v1.10).** When tables and columns are renamed, EF Core generates migrations that **drop the table and create it again**, and the data with it. I wrote them by hand with `RenameTable` and `RenameColumn`, and tested them first on a copy of the database. Enums are stored as text, so renaming an enum value was also a data migration. → [`RenombradoEsquemaIngles.cs`](backend/MediaOrganizer.Infrastructure/Migrations/20260716181758_RenombradoEsquemaIngles.cs)

**Facebook answered "200 OK" to say "you can't see this" (v1.11).** To know whether a link is still alive, the HTTP status was not enough: Facebook returns 200 with its login screen. The app showed "✅ Available" right above "Log in to see this". I solved it with a heuristic on the page title, which also requires a short title so an article about "how to log in" is not mistaken for a login wall. → [`LinkPreviewMapper.cs`](backend/MediaOrganizer.Application/Common/LinkPreviewMapper.cs)

**The same link written five ways (v1.2).** `youtu.be/x`, `youtube.com/watch?v=x&utm_source=whatsapp`, `m.youtube.com/...`: they are the same video. A pure function normalizes the URL (host, tracking parameters, parameter order) and a `UNIQUE` index in the database prevents duplicates. → [`UrlNormalizer.cs`](backend/MediaOrganizer.Domain/Common/UrlNormalizer.cs)

## How I work with AI agents

I built the app with Claude Code, but not by improvising. Every version follows the same flow, documented in [`METODOLOGIA-PROYECTOS.md`](METODOLOGIA-PROYECTOS.md) and [`CLAUDE.md`](CLAUDE.md):

1. **Specify.** Each feature starts as a PRD ([`docs/prd/`](docs/prd/)) with numbered requirements. Questions that change the scope are asked first, not assumed.
2. **Ask for approval.** The agent stops before adding a library, changing the scope or touching my machine, and proposes one concrete option with its reasoning.
3. **Build and verify by running it.** Compiling is not enough: the API is tested over HTTP and the app in the browser. Every recorded bug showed up that way, and each one is explained in [`COMANDOS.en.md`](COMANDOS.en.md).
4. **Document.** First the system snapshot is rewritten ([`ESTADO-DEL-SISTEMA.en.md`](ESTADO-DEL-SISTEMA.en.md)); then the what's-new notes, concepts and diagrams are added.

The data is real, so some rules are not negotiable: back up before any migration, test migrations on a copy, and never delete or overwrite the user's files. `CLAUDE.md` also keeps the "traps already paid for": mistakes that were expensive once and are not repeated.

**What this project does not have, and why.** Most of it was built in July 2026 with PRDs and manual verification, before I adopted a flow with *specs*, TDD and subagents in my other project, [Chunker](https://github.com/IrvingDevBo/chunker-sistema-de-estudio). That is why the tests here did not drive development: they were added at publication time and cover only the pure policy. Together, the two projects show that evolution.

## How the project evolved

**July 1–6, 2026 · The idea and the foundation.** It comes from a concrete problem: hundreds of videos and links saved in WhatsApp, impossible to find. The architecture is decided (local web app, physical folders plus a database, an inbox) and the base PRDs are written. The first database migration is from July 5.

**July 2026 · One version per feature (v1.1 → v1.9).** Descriptions with dictation and hashtags, accent-insensitive search, turning a link into a video, link deduplication, direct download, publication date, recursive scan, the app's own trash folder, workspaces, emoji categories and quick classification. Also two fixes found while using it with real data (see [Real problems I solved](#real-problems-i-solved)).

**July 16–17, 2026 · All the code to English (v1.10).** The code, the database schema and the HTTP contract moved from Spanish to English **without losing data**: the migrations were written by hand with `RenameTable` and `RenameColumn`, because the ones EF generated dropped and recreated the tables. The interface and comments stay in Spanish.

**November 2026 · Link preview (v1.11).** Knowing whether a link is still alive without opening it. Using it revealed the case of Facebook answering `200 OK` with its login screen.

**December 2026 · Publication.** Before making the repository public, the tests and CI were added, the JWT key moved to *user secrets*, dependencies with known vulnerabilities were updated and the code got a security review (see below).

### My own decisions

- **The file really moves.** The folders keep working without the app: if I stop using it tomorrow, everything stays organized on disk.
- **Never delete permanently.** Deleting means moving to *Para eliminar*; emptying it is the user's decision.
- **When in doubt, don't claim.** If the app is not sure a link is dead, it shows ❓ instead of ⛔. A false "dead" would make you delete a good link.
- **Local and simple:** one SQLite file per workspace, on your computer, no cloud.

## Where to look

- [`backend/MediaOrganizer.Domain/Common/`](backend/MediaOrganizer.Domain/Common/) and [`backend/MediaOrganizer.Application/Common/`](backend/MediaOrganizer.Application/Common/): the pure policy.
- [`backend/MediaOrganizer.Tests/`](backend/MediaOrganizer.Tests/): its tests.
- [`backend/MediaOrganizer.Infrastructure/Migrations/`](backend/MediaOrganizer.Infrastructure/Migrations/): including the hand-written rename migration.
- [`frontend/src/features/`](frontend/src/features/): one folder per feature.
- [`CONCEPTOS.en.md`](CONCEPTOS.en.md) and [`ARQUITECTURA.en.md`](ARQUITECTURA.en.md): every technical decision, explained.
- [`GUIA-TECNICA.en.md`](GUIA-TECNICA.en.md): full installation, usage, API and what's new in each version.

## How to run it

Requirements: **Windows 10/11** (the app uses the Windows Recycle Bin and Explorer), **.NET 8 SDK or later** and **Node.js 20+**. The database is SQLite and creates itself.

```powershell
# Backend (http://localhost:5058, Swagger at /swagger)
cd backend\MediaOrganizer.API
dotnet user-secrets set "Jwt:Key" "<a random key of 32+ characters>"
dotnet run

# Frontend (http://localhost:5173), in another terminal
cd frontend
npm install
npm run dev

# Tests
dotnet test backend\MediaOrganizer.slnx
```

The JWT key in `appsettings.json` is a sample value: without your own, the app still starts but warns in the log. Link download and preview need `yt-dlp.exe` and `ffmpeg.exe` in a `tools\` folder; the steps are in the [technical guide](GUIA-TECNICA.en.md#2-installation).

## Security and known limits

It is a **local** app: it only listens on `localhost` and is meant for one person on their own computer.

- Before publishing it, the code that touches the disk and processes was reviewed. Two points were fixed: yt-dlp arguments are now passed one by one (a URL with quotes could sneak in options such as `--exec`), and a category can no longer be called `..` (its folder would have pointed outside the organized folder).
- **Limits accepted on purpose:** user registration is open and data is not separated per user within a workspace; the workspace endpoints do not require a session, because the login needs them before a token exists. Exposing the app on a network would require changing that first.
- Video download is for **personal use**: respect each platform's terms and the content's copyright.

## Credits

- [yt-dlp](https://github.com/yt-dlp/yt-dlp) and [FFmpeg](https://ffmpeg.org/) do the downloading and previewing. They are not distributed with this repository.
- [Mantine](https://mantine.dev/) for the interface.

Media Organizer is a personal, independent project. It is not affiliated with WhatsApp, YouTube, Facebook or any other platform.

## About this repository

In development since July 2026. The Git history starts on July 16, 2026 with a snapshot of version 1.9 (everything earlier goes into that first commit); every change is recorded from there on. Published in December 2026 as a portfolio, **keeping the full commit history**. Before publishing, a local configuration key and the author's personal email were removed from the history.

The project documentation is in Spanish and English; the code, in English; the interface, in Spanish.
