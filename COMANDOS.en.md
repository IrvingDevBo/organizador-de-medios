# 🖥️ COMMANDS — Every command used to build the app

> 🇪🇸 Versión en español: [COMANDOS.md](COMANDOS.md)

This document walks through, **in the same order they were run**, the terminal commands (PowerShell / CLI) used to create the project from scratch. For each one it explains: **what it does**, **what each part means** and **why it belonged at that moment**.

It deliberately includes some commands that **failed**, because the error and its fix teach as much as the correct command.

> **How to read it.** The blocks starting with `>` on an explanation line break down the syntax. If you only want the final working recipe, jump to the [summary table](#summary-table-of-commands) and to [day-to-day commands](#day-to-day-commands).
>
> 🔤 **v1.10 notice.** This document is a **historical record**: the `curl`s in phases 0–13 use the routes **of their time** (`api/categorias`, `api/descargas`…) because those are the ones that were actually run. Since v1.10 the routes are in English (`api/categories`, `api/downloads`…). The mapping table is in the [GUIA-TECNICA](GUIA-TECNICA.en.md#whats-new-in-v110--es--en-rename), and the updated commands in [Phase 14](#phase-14--v110-es--en-rename).

---

## Index

- [Phase 0 — Check the environment](#phase-0--check-the-environment)
- [Phase 1 — Create the backend structure](#phase-1--create-the-backend-structure-clean-architecture)
- [Phase 2 — Build the backend](#phase-2--build-the-backend)
- [Phase 3 — Database and migrations (EF Core)](#phase-3--database-and-migrations-ef-core)
- [Phase 4 — Run and test the backend](#phase-4--run-and-test-the-backend)
- [Phase 5 — Create the frontend (Vite + React)](#phase-5--create-the-frontend-vite--react)
- [Phase 6 — Build the frontend](#phase-6--build-the-frontend)
- [Phase 7 — Add Mantine (redesign)](#phase-7--add-mantine-redesign)
- [🆕 Phase 8 — v1.1 features (description, search, link→video)](#phase-8--v11-features-description-search-linkvideo)
- [🆕 Phase 9 — v1.2 features (duplicates, direct download)](#phase-9--v12-features-duplicates-direct-download)
- [🆕 Phase 10 — v1.3 feature (publication date)](#phase-10--v13-feature-publication-date)
- [🆕 Phase 11 — v1.4 feature (recursive inbox, app-owned trash)](#phase-11--v14-feature-recursive-inbox-app-owned-trash)
- [🆕 Phase 12 — v1.5 feature (workspaces)](#phase-12--v15-feature-workspaces)
- [🆕 Phase 13 — v1.8 feature (category icons and quick classify)](#phase-13--v18-feature-category-icons-and-quick-classify)
- [🔤 Phase 14 — v1.10 ES → EN rename](#phase-14--v110-es--en-rename)
- [🆕 Phase 15 — v1.11 link previews and viewer layout](#phase-15--v111-link-previews-and-viewer-layout)
- [🌐 Phase 16 — Publication prep (portfolio)](#phase-16--publication-prep-portfolio)
- [Utility and cleanup commands](#utility-and-cleanup-commands)
- [Summary table of commands](#summary-table-of-commands)
- [Day-to-day commands](#day-to-day-commands)

---

## Phase 0 — Check the environment

**Why first:** before generating anything you need to know which tools and versions are installed. The .NET SDK version decides which templates and `TargetFramework`s are available; without Node/npm you cannot build the frontend.

```powershell
dotnet --version; node --version; npm --version; Get-ChildItem D:\Organizador
```

> - `dotnet --version` → prints the active **.NET SDK** version (gave `10.0.203`).
> - `node --version` / `npm --version` → the versions of Node.js and npm (its package manager).
> - `;` in PowerShell **chains commands**: it runs one after another on the same line, regardless of whether the previous one failed (unlike `&&`, which does not exist in classic PowerShell).
> - `Get-ChildItem` is PowerShell's `ls`/`dir`: it lists a folder's contents (here, to see whether `D:\Organizador` already had anything).

```powershell
dotnet --list-runtimes; dotnet --list-sdks
```

> - `--list-runtimes` → lists the installed **runtimes** (what *runs* already-compiled apps).
> - `--list-sdks` → lists the **SDKs** (what *compiles* and brings the tooling).
> - **A key finding:** there was a `.NET 10` runtime but **no** `.NET 8`. That later forced the use of `<RollForward>LatestMajor</RollForward>` in the `.csproj`s (so a .NET 8 binary runs on runtime 10) and the `DOTNET_ROLL_FORWARD` variable for the EF tool. Detecting this here avoided errors later on.

---

## Phase 1 — Create the backend structure (Clean Architecture)

**Why in this order:** first the **solution** (the container), then the **projects** (the 4 layers), then **linking** them and **restoring** packages. You cannot build until everything is linked.

### 1.1 Create the solution and (a failed attempt at) the projects

```powershell
dotnet new sln -n MediaOrganizer
dotnet new classlib -n MediaOrganizer.Domain -f net8.0
dotnet new webapi -n MediaOrganizer.API -f net8.0 --use-controllers
```

> - `dotnet new sln` → creates a **solution** file (`.sln`/`.slnx`): an index that groups several projects so they build together.
>   - `-n MediaOrganizer` → *name*, the file's name.
> - `dotnet new classlib` → creates a **class library** (a project with no entry point; it produces a reusable `.dll`). Used for Domain, Application and Infrastructure.
> - `dotnet new webapi` → creates an ASP.NET Core **web API** project (this one does have an entry point; it is the one that runs).
>   - `--use-controllers` → uses the **MVC controller** style (classes with `[HttpGet]`, etc.) instead of "minimal APIs". The PRD asked for controllers.
>   - `-f net8.0` → *framework*: sets the `TargetFramework`.
>
> **Why it failed:** the installed SDK (10) **no longer offers the template for `net8.0`** (`"net8.0" is not a valid value for -f`). `dotnet new` templates only generate for the versions the SDK knows.
>
> **The fix** was not to fight the template, but to **create the folders by hand and write the `.csproj`s myself**, setting `<TargetFramework>net8.0</TargetFramework>` inside the file. A `.csproj` is just XML: it can be written directly, with no template.

### 1.2 Create the project folders manually

```powershell
'MediaOrganizer.Domain','MediaOrganizer.Application','MediaOrganizer.Infrastructure','MediaOrganizer.API' | ForEach-Object { New-Item -ItemType Directory -Force $_ | Out-Null }
```

> - `'a','b',...` → an **array** of strings (the names of the 4 folders).
> - `|` (pipe) → passes each element of the array to the next command.
> - `ForEach-Object { ... }` → runs the block **once per element**; `$_` is "the current element".
> - `New-Item -ItemType Directory -Force $_` → creates the folder with that name. `-Force` means it does not fail if it already exists (the equivalent of `mkdir -p`).
> - `| Out-Null` → **discards the output** (New-Item prints the created object; we did not want that noise on screen).

*(After this, each layer's `.csproj` files and the source code were written using the editor, not the terminal.)*

### 1.3 Link the projects to the solution and restore packages

```powershell
dotnet sln add MediaOrganizer.Domain MediaOrganizer.Application MediaOrganizer.Infrastructure MediaOrganizer.API
dotnet restore
```

> - `dotnet sln add <projects>` → **registers** each project in the solution, so `dotnet build`/`restore` processes them together and respects the dependency order between layers.
> - `dotnet restore` → reads each `.csproj`, **downloads from NuGet** all the declared packages (`<PackageReference>`: EF Core, JWT, FluentValidation…) and resolves the references between projects. Without restore there is nothing to build with.
> - **Why here:** restore comes after the `.csproj`s are written and linked, because restore needs to know which packages each project asks for.

---

## Phase 2 — Build the backend

**Why:** building is the first real proof that the code and the dependencies fit together. It was built as soon as the backend was written, to catch errors early.

```powershell
dotnet build
```

> - `dotnet build` → **builds** the whole solution (all the layers in dependency order) and produces the `.dll`s. It includes an implicit `restore`.
> - **First attempt:** failed with `error CS1061: ... AddValidatorsFromAssembly`. A NuGet package was missing (`FluentValidation.DependencyInjectionExtensions`). It was added to the `.csproj` and rebuilt.
> - **Second attempt:** `Build succeeded. 0 Errors`. The *build → read the error → fix → rebuild* cycle is the normal development flow.

A variant used to shorten the on-screen output:

```powershell
dotnet build 2>&1 | Select-Object -Last 12
```

> - `2>&1` → **redirects** the error stream (2) into standard output (1), so both can be filtered together.
> - `| Select-Object -Last 12` → keeps the **last 12 lines** (the build summary), hiding the long detail. It is the equivalent of `| tail -n 12`.

---

## Phase 3 — Database and migrations (EF Core)

**Why here:** with the entities and the `DbContext` already written, the SQL schema has to be generated. With **Code First**, that schema is born from a *migration* generated by the `dotnet-ef` tool.

### 3.1 Install the dotnet-ef tool as a local tool

```powershell
dotnet new tool-manifest --force
dotnet tool install dotnet-ef --version 8.0.11
```

> - `dotnet new tool-manifest` → creates `dotnet-tools.json`, a file that registers **per-project command-line tools** (not global ones). That way whoever clones the repo installs the same version with `dotnet tool restore`.
>   - `--force` → overwrites it if it already existed.
> - `dotnet tool install dotnet-ef` → installs **EF Core Tools**, which provides the `dotnet ef ...` commands (creating migrations, updating the DB).
>   - `--version 8.0.11` → version **8** is pinned on purpose, to match the project's EF Core 8 packages (mixing the version 10 tool with version 8 packages can cause problems).

### 3.2 Generate the first migration

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add InitialCreate --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
```

> - `$env:DOTNET_ROLL_FORWARD='LatestMajor'` → defines an **environment variable** for this PowerShell session. `RollForward=LatestMajor` authorizes the tool (compiled for .NET 8) to **run on the installed .NET 10 runtime**. Without this, `dotnet ef` would not start.
>   - In PowerShell, environment variables are read/written with the `$env:` prefix.
> - `dotnet ef migrations add InitialCreate` → generates a **migration** called `InitialCreate`: C# code describing how to create the tables from the entities and the `DbContext`.
> - `--project MediaOrganizer.Infrastructure` → where the **`DbContext` lives** and where the `Migrations/` folder will be saved.
> - `--startup-project MediaOrganizer.API` → the project **that starts up** (it has the connection string and the DI configuration). EF needs both: one has the model, the other knows how to build it.
>
> **First attempt:** failed with `Your startup project 'MediaOrganizer.API' doesn't reference Microsoft.EntityFrameworkCore.Design`. The EF tool needs that package **in the startup project too**. `Microsoft.EntityFrameworkCore.Design` was added to the API's `.csproj` and the second attempt generated the migration (`Done.`).
>
> The migration does **not** touch the database yet: it only writes the "blueprint". The real DB is created when the migration is applied, which here happens automatically when the API starts (`db.Database.Migrate()` in `Program.cs`).

The equivalent command to apply migrations by hand (documented in the GUIA-TECNICA; it was not necessary to run it because the app does it itself):

```powershell
dotnet ef database update --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
```

> - `database update` → **applies** the pending migrations: it creates/updates the `organizador.db` file with the tables.

---

## Phase 4 — Run and test the backend

**Why:** to verify end to end (register → login → move a real file) before touching the frontend. If the API does not work, the frontend will not either.

```powershell
dotnet run --no-build
```

> - `dotnet run` → **builds and runs** the startup project; it brings up the web server at `http://localhost:5058`.
> - `--no-build` → **skips rebuilding** because `dotnet build` had just been done. It saves time.
> - It was launched in the **background** so the terminal stayed free and test requests could be sent while it ran.

The API tests were done with **`curl`** (a command-line HTTP client). Representative examples:

```bash
# Register and get a JWT token
curl -s -X POST http://localhost:5058/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"ejemplo@test.local","password":"contrasena-de-ejemplo"}'

# Store the token in a variable and use it on a protected endpoint
TOKEN=$(curl -s -X POST http://localhost:5058/api/auth/login ... | sed -E 's/.*"token":"([^"]+)".*/\1/')
curl -s -H "Authorization: Bearer $TOKEN" http://localhost:5058/api/categorias
```

> - `curl` → makes HTTP requests from the terminal.
>   - `-s` → *silent*, no progress bar.
>   - `-X POST` → the HTTP **method** (POST to create).
>   - `-H "..."` → adds a **header** (here, the content type and the authorization token).
>   - `-d '{...}'` → the request's **body** (the JSON data).
> - `TOKEN=$(...)` → stores a command's output in a **variable** (Bash syntax, not PowerShell).
> - `sed -E 's/.../.../'` → extracts the token from the JSON with a regular expression.
> - This verified: 401 without a token, 400 with invalid data, and the full flow of classifying/moving a real file.
>
> 🔤 `api/categorias` is now `api/categories` (v1.10).

---

## Phase 5 — Create the frontend (Vite + React)

**Why in this order:** the backend is already tested; now the interface. **Vite** was used, a tool that generates and serves modern frontend projects very fast.

```powershell
npm create vite@latest frontend -- --template react-ts
```

> - `npm create vite@latest` → downloads and runs Vite's **project generator** (its latest version).
> - `frontend` → the name of the folder to create.
> - `--` → a separator: everything after it are arguments **for Vite**, not for npm.
> - `--template react-ts` → uses the **React + TypeScript** template.

```powershell
npm install
npm install axios react-router-dom
```

> - `npm install` (with no arguments) → reads `package.json` and **installs all the dependencies** into `node_modules/`. Mandatory after generating the project.
> - `npm install axios react-router-dom` → adds **two libraries** to the project and saves them in `package.json`:
>   - `axios` → an HTTP client to talk to the API (with interceptors for the JWT).
>   - `react-router-dom` → routing and protected routes.
> - **Why two commands:** the first installs what the template already brought; the second adds the new libraries the project needs.

```powershell
Remove-Item src\App.tsx, src\main.tsx, src\index.css, src\App.css, src\assets\react.svg -Force -ErrorAction SilentlyContinue
```

> - `Remove-Item` → deletes files (PowerShell's `rm`). The template's example files were removed to replace them with our own.
>   - `-Force` → deletes without asking.
>   - `-ErrorAction SilentlyContinue` → **if some file does not exist, it does not throw** and carries on. Useful when you are not certain which files the template brings.

---

## Phase 6 — Build the frontend

**Why:** as with the backend, building validates that TypeScript and the components fit together before opening the browser.

```powershell
npx tsc -b
npm run build
```

> - `npx tsc -b` → runs the **TypeScript compiler** in *build* mode (`-b`), which checks the types of the whole project. `npx` runs a locally installed tool without having to install it globally.
> - `npm run build` → runs the `build` script defined in `package.json` (which does `tsc -b && vite build`): it checks types **and** generates the production-optimized version in `dist/`.
> - **The first attempt failed** with `error TS2783: 'categoriaId' is specified more than once` — an object with a repeated property. The code was fixed and the second `npm run build` finished with `✓ built`.
> - For day-to-day work `npm run dev` is used (a development server with hot reload), not `build`. The `build` was only to **verify** that everything compiles.

---

## Phase 7 — Add Mantine (redesign)

**Why later:** the app already worked end to end; Mantine was a later **visual** improvement, on request. First you install the library and its configuration, then you rewrite the screens, then you rebuild.

```powershell
npm install @mantine/core@^8 @mantine/hooks@^8 @mantine/notifications@^8
npm install -D postcss postcss-preset-mantine postcss-simple-vars
```

> - The first command → installs the **Mantine packages** (components, hooks and notifications).
>   - `@mantine/core@^8` → the `@8` pins **major version 8** (the first one compatible with React 19). The `^` allows minor updates (8.x) but not jumping to 9.
> - The second command → installs the **PostCSS** tooling Mantine requires to process its styles.
>   - `-D` (= `--save-dev`) → saves them as **development dependencies**: they are used to *build* the app, but are not part of the final product running in the browser. (axios or react go without `-D` because they do run in the browser.)

```powershell
(Get-Content node_modules\@mantine\core\package.json | ConvertFrom-Json).version
```

> - A verification command: it confirms **which exact version** of Mantine got installed (gave `8.3.18`).
> - `Get-Content` → reads the file (PowerShell's `cat`).
> - `| ConvertFrom-Json` → turns the JSON text into a PowerShell **object**.
> - `(...).version` → accesses that object's `version` property. It is more robust than searching the text by hand.

```powershell
npm run build
```

> - It was rebuilt after rewriting the screens with Mantine. It failed once due to an unused `import` (`error TS6133: 'Anchor' is declared but never read`) — TypeScript is strict about dead imports. The import was removed and it built.

```powershell
dotnet build MediaOrganizer.API
```

> - At the end **only the API project** was rebuilt (naming it explicitly instead of the whole solution) after a backend fix. Building a single project is faster when you know the change was local.

---

## Phase 8 — v1.1 features (description, search, link→video)

**Context (why this phase exists):** in July 2026 three new PRDs were implemented (in `docs/prd/`). What is notable is what was **NOT** needed: not a single `npm install` or `dotnet add package` — dictation uses the browser's native Web Speech API and the video upload uses standard multipart. The only new commands were database and verification ones.

### 8.1 The features' migration

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add DescripcionEtiquetasYConversionLinks --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
```

> - The same mechanics as Phase 3, a new name: this migration adds the `Descripcion`/`DescripcionNormalizada`/`NombreNormalizado`/`UrlOrigen` columns to Items and creates the `Etiquetas`, `ItemEtiquetas`, `CamposCategoria` and `ItemValoresCampo` tables.
> - **A repeated trap (and a lesson):** after `migrations add` you have to **rebuild** before `dotnet run --no-build`. The migration is generated as C# code *after* the build that `dotnet ef` performs; if you start with the old binary, `Database.Migrate()` does not see it and the app fails with `table Items has no column named Descripcion`. It happened to us in v1.0 and again here: `migrations add` → `dotnet build` → `dotnet run`.

### 8.2 Testing a multipart upload with curl

```bash
curl -X POST "http://localhost:5058/api/items/123/convertir-a-video" \
  -H "Authorization: Bearer $TOKEN" \
  -F "archivo=@C:/path/to/video.mp4;type=video/mp4" \
  -F "categoriaId=1" -F "estrellas=4" \
  -F "descripcion=test video #receta"
```

> - `-F` (*form*) → builds a **multipart/form-data** request: each `-F` is a form field; `@path` attaches a file's CONTENTS; `;type=...` sets its content-type.
> - **Windows traps we found:** (1) curl.exe is a native binary → inside `-F` the path must be Windows-style (`C:/...`), not git-bash style (`/c/...`), because bash does not translate it there (it fails with `curl: (26)`); (2) file names with `ñ`/spaces can fail in `-F` — for testing, simple names are better; (3) JSON with accents pasted in the terminal can travel badly encoded — writing it to a file and using `--data @file` avoids it.
>
> 🔤 In v1.10 this endpoint became `convert-to-video` and its fields `file`/`categoryId`/`stars`/`description`.

### 8.3 A one-off data fix with Node + embedded SQLite

```bash
node -e "
const { DatabaseSync } = require('node:sqlite');
const db = new DatabaseSync('D:/Organizador/backend/MediaOrganizer.API/organizador.db');
console.log(db.prepare('SELECT Id, Estado FROM Items WHERE Id = 5').get());
db.close();
"
```

> - `node -e "..."` → runs JavaScript straight from the terminal, without creating a file.
> - `node:sqlite` → a module **included in Node 22+**: it lets you open the app's DB without installing anything.
> - **Why it was used:** during testing I mistakenly classified a REAL item (I assumed its id without checking). The API had no "unclassify" endpoint, so it was corrected with a direct UPDATE, **with the API stopped** so as not to touch the DB while it was live. A double lesson: (1) verify ids before operating on data, (2) knowing how to touch the DB by hand is the last resort, not the normal flow.

---

## Phase 9 — v1.2 features (duplicates, direct download)

**Context:** the duplicate links and direct download PRDs (July 2026). This phase's peculiarity: the second feature depends on **external executables** (yt-dlp and ffmpeg), and it was decided (consulted) to install them **inside the project** in `tools/` instead of in the system.

### 9.1 Check whether a tool is installed

```powershell
$yt = Get-Command yt-dlp -ErrorAction SilentlyContinue
if ($yt) { yt-dlp --version } else { 'NOT INSTALLED' }
```

> - `Get-Command <name>` → looks for an executable on the PATH (the equivalent of `which` on Linux). It returns `$null` if it does not exist — hence the `-ErrorAction SilentlyContinue`.
> - **Why first:** before downloading anything, know what is there. They were not → authorization was requested to install them (modifying the system or the project is always consulted).

### 9.2 Download the binaries into the project folder

```powershell
New-Item -ItemType Directory -Force D:\Organizador\tools | Out-Null
$ProgressPreference = 'SilentlyContinue'
Invoke-WebRequest "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe" -OutFile "D:\Organizador\tools\yt-dlp.exe"
Invoke-WebRequest "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip" -OutFile "$env:TEMP\ffmpeg.zip"
Expand-Archive "$env:TEMP\ffmpeg.zip" "$env:TEMP\ffmpeg-extract" -Force
```

> - `Invoke-WebRequest -OutFile` → downloads a file from a URL (PowerShell's `curl -o`/`wget`).
> - `$ProgressPreference = 'SilentlyContinue'` → turns off PowerShell's progress bar; without this, `Invoke-WebRequest` is **vastly** slower on large downloads (it redraws the bar for every block).
> - `Expand-Archive` → unzips a .zip. ffmpeg is distributed as a zip with folders; afterwards only `ffmpeg.exe` and `ffprobe.exe` are copied with `Copy-Item` and the rest is deleted.
> - **Why into `tools/` and not `winget install`:** reversible (delete the folder), without touching the PATH or the registry, and the project stays self-contained. Updating yt-dlp = repeating the first download.

### 9.3 Test yt-dlp by hand (useful for diagnosing)

```powershell
cd D:\Organizador\tools
.\yt-dlp.exe --newline --no-playlist -f "bv*[height<=1080]+ba/b" --merge-output-format mp4 "https://..."
```

> - `--newline` → each progress step on a new line (so the backend can parse the progress).
> - `-f "bv*[height<=1080]+ba/b"` → *format*: best video up to 1080p + best audio, or the best combined as a fallback.
> - `--merge-output-format mp4` → if video and audio come separately, ffmpeg merges them into an mp4.
> - **To diagnose:** if the app says "could not download", running yt-dlp by hand against that URL shows the raw error (e.g. `ERROR: Unsupported URL` = the page has no video).

### 9.4 The phase's migration

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add UrlNormalizadaDuplicados --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
dotnet build MediaOrganizer.API   # ← ALWAYS rebuild after generating the migration!
```

> - It adds the `UrlNormalizada` column with its UNIQUE index. This time the Phase 8 trap did **not** catch us: it was rebuilt immediately after generating the migration, in the same command.

---

## Phase 10 — v1.3 feature (publication date)

**Context:** the "Publication date" PRD. Zero new tools (it reuses yt-dlp). The interesting commands were test ones, and one of them forced me to be careful with **your real data**.

### 10.1 Test yt-dlp in metadata mode (without downloading)

```powershell
cd D:\Organizador\tools
.\yt-dlp.exe --dump-single-json --skip-download --no-warnings "https://www.youtube.com/watch?v=jNQXAC9IVRw"
```

> - `--dump-single-json` → prints ALL the video's metadata as JSON, without downloading anything.
> - `--skip-download` → reinforces that it should not fetch the file.
> - It is useful to see which fields exist (`upload_date`, `timestamp`, `title`, `uploader`…). That is how I confirmed where to get the date from before writing the parser in C#.

### 10.2 The phase's migration

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add FechaPublicacionLinks --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
dotnet build MediaOrganizer.API
```

> - It adds `FechaPublicacion` and `FechaPublicacionConsultada`. A familiar routine by now (rebuild in the same step).

### 10.3 The lesson that keeps repeating: do NOT touch the ~2000 real links while testing

The dates batch walks **every** unqueried link — in your inbox that is ~2000. Testing it "for real" would have made 2000 network queries to the platforms (with a risk of being blocked) and mutated your data. What I did:

```bash
# Start the batch and cancel it A FEW SECONDS LATER, only to verify the state machine
curl -s -X POST http://localhost:5058/api/fechas/actualizar -H "Authorization: Bearer $TOKEN"
sleep 1; curl -s .../api/fechas/actual   # see "procesando", total 2027
curl -s -X POST http://localhost:5058/api/fechas/cancelar -H "Authorization: Bearer $TOKEN"

# Then check with node:sqlite HOW MANY real links it managed to touch, and REVERT them
node -e "const {DatabaseSync}=require('node:sqlite'); const db=new DatabaseSync('...organizador.db');
  db.exec('UPDATE Items SET FechaPublicacion=NULL, FechaPublicacionConsultada=0 WHERE Id=67'); db.close();"
```

> - The batch managed to process **1** real link (it got its correct date) before cancelling; I **reverted** it to leave your data intact.
> - **A double lesson, again:** (1) every test against real data is cleaned up afterwards; (2) "batch" actions over the user's data are tested with start-and-cancel, never letting them run to completion.

### 10.4 A bug that only showed up while testing (not while compiling)

Cancelling the batch did not interrupt the in-flight link's query (it waited up to 30 s) and left an orphaned `yt-dlp.exe`. It compiled perfectly; the problem was only visible **while running**. It was fixed by linking the cancellation tokens and killing the process. The moral: `dotnet build` tells you the code is valid, not that it does the right thing — you have to run it.

---

## Phase 11 — v1.4 feature (recursive inbox, app-owned trash)

**Context:** the "Recursive inbox and app-owned trash" PRD. No new tools or packages; this phase's commands were the routine migration and file system tests.

### 11.1 The phase's migration

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add RutaParaEliminar --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
dotnet build MediaOrganizer.API
```

> - It adds the `RutaParaEliminar` column (nullable) to the settings. Same routine: rebuild in the same step.

### 11.2 Test the recursive scan with a nested structure

```bash
mkdir -p "/d/Medios/Inbox/claude-prueba/nivel2"
printf 'test video' > "/d/Medios/Inbox/claude-prueba/nivel2/video-anidado-claude.mp4"
```

> - `mkdir -p` → creates the whole chain of folders at once (in bash; the PowerShell equivalent is `New-Item -ItemType Directory -Force`).
> - `printf '...' > file` → creates a file with that content (a fake "video" is enough to test the move).
> - **The testing method:** a file with an unmistakable name (`-claude`), two levels deep, and then verify: (1) that the scan finds it, (2) that classifying it lands it in `Organizado\Category\`, (3) that `claude-prueba\nivel2` disappeared for being left empty, (4) that the inbox root is still alive, and (5) that a folder WITH another file inside is **not** deleted (the important safeguard). All with its own test category, and a full cleanup at the end — the usual routine with real data nearby.

---

## Phase 12 — v1.5 feature (workspaces)

**Context:** the "Workspaces" PRD. A phase notable for what it did NOT have: **no EF migration and no new packages** — the workspace registry is an app-level `espacios.json` and the DB switch is dynamic DI. The commands were test ones.

### 12.1 View the workspace registry

```powershell
Get-Content D:\Organizador\backend\MediaOrganizer.API\espacios.json
```

> - The file that decides which library is active. It is created by itself on the first startup (seeded with "Personal" → your current DB). Editing it by hand is not needed: the app manages it through the UI/API.
>
> 🔤 In v1.10 its keys were migrated to English (`Active`/`Workspaces`/`Name`/`File`) — see [Phase 14](#phase-14--v110-es--en-rename).

### 12.2 The error that confirmed a real bug

```
rm: cannot remove 'espacios/pruebaespacio.db': Device or resource busy
```

> - When trying to delete a test workspace's DB (with the app running), Windows had it locked: the **SQLite connection pool** keeps previous workspaces' `.db` files open even when they are no longer active.
> - **Fix:** call `SqliteConnection.ClearAllPools()` when switching workspace. Once again the usual moral: no build detects this — it showed up **while running** the test data cleanup.

---

## Phase 13 — v1.8 feature (category icons and quick classify)

**Context:** the "Categories as icons + quick classify" PRD. A small migration (`IconoCategoria`) and, above all, a **testing lesson** that keeps repeating.

### 13.1 The migration

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add IconoCategoria --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
dotnet build MediaOrganizer.API
```

> - It adds the `Icono` column. A familiar routine (rebuild in the same step).

### 13.2 A terminal trap: emojis in the curl body

While testing, an emoji in the inline body came out corrupted:

```bash
# WRONG: the Windows console turns 🍳 into "??" before the request even leaves
curl -d '{"nombre":"X","icono":"🍳"}' ...
# the emoji arrived as U+3F U+3F ("??")
```

> - **It was not the app** — the app stored U+3F because the emoji arrived already broken from the terminal (the console's codepage cannot represent 🍳). It is exactly the same trap as with accents (Phase 8).
> - **The right way to test:** write the body with Node (guaranteed UTF-8) and send it as a file:
> ```bash
> node -e "require('fs').writeFileSync('body.json', JSON.stringify({nombre:'X', icono:'🍳'}))"
> curl --data @body.json ...
> # verified at byte level: U+1F373 ✓
> ```
> - **The lesson (again):** when something looks "broken" in a terminal test, suspect the **console's codepage** first, not the app. The browser sends real UTF-8, so in normal use it never fails.

### 13.3 A testing artefact: a "stale" category list in the UI

> - When creating a category via the API **with the page already open**, its buttons did not appear: `useCategories` loads the list on mount, so the UI had a previous copy. The new category only showed up after **reloading** the page. It is not a bug — it is that the frontend's state is a snapshot from load time. A lesson for testing stateful UIs: if you changed data from outside, reload before assuming something is broken.

---

## Phase 14 — v1.10 ES → EN rename

> A cross-cutting change with no new features: code, DB schema and HTTP contract to English. The delicate part was not renaming, but **not losing the 15,151 real items** along the way.

### 14.1 Inspect the real DB BEFORE writing the migration

There is no `sqlite3` and no Python on this machine, so a throwaway SQL runner was compiled (a console project with `Microsoft.Data.Sqlite`) outside the repo.

```powershell
# Which enum values are REALLY in each database
SELECT 'TIPO' k, Tipo v, COUNT(*) n FROM Items GROUP BY Tipo
UNION ALL SELECT 'ESTADO', Estado, COUNT(*) FROM Items GROUP BY Estado;
```

> - **This found the phase's most expensive bug.** The plan listed 4 enum UPDATEs. The query revealed **89 rows with `Tipo='Archivo'`**, which was not on the list: without its UPDATE, those 89 items would throw when materialized. And the table was not called `MediaItems` (as the plan's sample SQL said) but **`Items`**: EF takes the name from the `DbSet`, not from the type.
> - **The lesson:** query the real data before trusting a document, even one you wrote yourself.

### 14.2 Generate the migration… and throw its contents away

```powershell
dotnet ef migrations add RenombradoEsquemaIngles --project backend/MediaOrganizer.Infrastructure --startup-project backend/MediaOrganizer.API
# → "An operation was scaffolded that may result in the loss of data."
```

> - EF compares the new model against the old snapshot and **cannot know** that `Categorias` and `Categories` are the same renamed table: it generated `DropTable` + `CreateTable` for 7 tables. Applying it would have **deleted the data**. It even mismatched columns by position (`RutaActual` → `PublishedAt`).
> - What was autogenerated and **is** useful was kept (the `.Designer.cs` and the model snapshot) and the body was **rewritten by hand** with `RenameTable`/`RenameColumn`, which preserve the data.

### 14.3 Test the migration on COPIES before touching the real thing

```powershell
dotnet ef migrations script 20260711205746_IconoCategoria 20260716181758_RenombradoEsquemaIngles `
  --project backend/MediaOrganizer.Infrastructure --startup-project backend/MediaOrganizer.API -o rename.sql
# apply rename.sql to copies of organizador.db and videos.db, and verify
```

> - `PRAGMA integrity_check` → `ok`, `PRAGMA foreign_key_check` → empty, and the counts intact. Only then was it applied to the real databases.

### 14.4 The `;` that EF does not add

The generated script failed with ``near "UPDATE": syntax error``.

> - **The cause:** EF appends the `;` terminator to the operations it generates itself (`ALTER TABLE`…), but it inserts the text of `migrationBuilder.Sql("…")` **verbatim**. Without a `;`, several consecutive statements are a syntax error.
> - **Why you do not see it with `database update`:** there each command is sent separately. It only appears when generating the *script*, which is what you would use to deploy.
> - **The rule:** every `migrationBuilder.Sql(...)` ends with `;`.

### 14.5 Migrate both workspaces through the app's own path

```powershell
# Starting the API migrates the ACTIVE workspace's DB. For the other one, activate it:
curl -X POST http://localhost:5058/api/workspaces/activate -H "Content-Type: application/json" -d '{"name":"videos"}'
curl -X POST http://localhost:5058/api/workspaces/activate -H "Content-Type: application/json" -d '{"name":"Personal"}'
```

> - `api/workspaces` is anonymous on purpose (login needs it before a token exists), so this works without credentials.

### 14.6 Verify the contract and the token's claim

```powershell
# A token from one workspace must be REJECTED in another (RF-E07)
curl -H "Authorization: Bearer $PERSONAL_TOKEN" http://localhost:5058/api/inbox   # → 401 with "videos" active
```

> - It confirms the `espacio` → `workspace` claim rename end to end.

### 14.7 The bug no compiler saw

Renaming variables with `sed` over words like `\bestado\b` or `\bnombre\b` **also rewrote comments and interface text**:

```
"Cola de pending"                    ← visible on screen
"📅 Actualizar dates"                ← visible on screen
"Convertir en video y classify"      ← a button
"El name del espacio es obligatorio" ← an error message
```

> - **Everything compiled and `tsc` passed clean.** Nobody reviews strings.
> - They showed up **while using the app** and with an explicit string sweep looking for English words inside Spanish text.
> - **Another classic:** a `\b` in `sed`'s *replacement* (not in the pattern) is not a word boundary, it is literal garbage: `carpetaPapelera` → `toDeleteFolderb`.
> - **The lesson:** a global replace does not distinguish code from language. After every `sed`, review the diff of comments and strings — or do not use `sed` where language matters.

### 14.8 A whole file escaped the inventory

The initial sweep searched for a **word list** (`categoria`, `nombre`, `ruta`…). `Pbkdf2PasswordHasher.cs` was 100% Spanish (`Iteraciones`, `TamanoSal`, `sal`, `partes`, `hashEsperado`) and **did not show up**: none of its words were on the list.

> - It was found at the end, with a sweep that extracted **all** the identifiers and filtered afterwards.
> - **The lesson:** a word-list inventory only finds what you already suspect. For "is anything left?", extract everything and filter, do not search for what you expect.
> - The hash format (`{iterations}.{salt}.{hash}`) stores the **value** `100000`, not the constant's name: existing passwords keep validating. Verified by comparing the format of the old hashes against a new one.

---

## Phase 15 — v1.11 link previews and viewer layout

A phase **without a migration**: preview metadata is not persisted. Startup was
checked to report `No migrations were applied. The database is already up to
date.`

### 15.1 Exercising the new endpoint and measuring the cache

```powershell
$token = (Invoke-RestMethod -Uri "http://localhost:5058/api/auth/login" -Method Post `
  -ContentType "application/json" `
  -Body (@{ email="v111.preview@test.local"; password="contrasena-de-ejemplo" } | ConvertTo-Json)).token
$H = @{ Authorization = "Bearer $token" }
$sw = [System.Diagnostics.Stopwatch]::StartNew()
Invoke-RestMethod -Uri "http://localhost:5058/api/links/2112/preview" -Headers $H
$sw.Elapsed.TotalSeconds
```

> - The `Stopwatch` *is* the cache verification (RF-C6): the **first** call took
>   4–5 s; the second, **2–124 ms**. Without measuring, "it is cached" is a
>   belief.
> - The three test links covered the three paths: a public YouTube video (yt-dlp
>   ✅ with duration and channel), a made-up id (⛔ `PrivateOrDeleted`) and an MDN
>   article (Open Graph fallback).

### 15.2 Test data: generating the video and image with ffmpeg

The real inbox is **2,002 links and zero files**, so "Delete above the viewer in
all three types" and quick-classify mode could not be verified without
material. It was generated with the ffmpeg already living in `tools/`:

```powershell
$ff = "D:\Organizador\tools\ffmpeg.exe"
& $ff -y -f lavfi -i "color=c=teal:s=640x360:d=1" -frames:v 1 "D:\Medios\Inbox\[TEST] imagen v111.png"
& $ff -y -f lavfi -i "testsrc=size=640x360:rate=15:duration=5" -f lavfi -i "sine=frequency=440:duration=5" `
     -c:v libx264 -pix_fmt yuv420p -c:a aac -shortest "D:\Medios\Inbox\[TEST] video v111.mp4"
```

> - `-f lavfi` generates **synthetic** video/audio: no need to find a real file
>   or copy anything of the user's.
> - **PowerShell trap:** `Get-ChildItem -Filter "[TEST]*"` **finds nothing**.
>   Square brackets are wildcards: `[TEST]` means "a character that is T, E or
>   S". Use `-LiteralPath`, or escape with a backtick (`` "`[TEST`]*" ``). It
>   looked like ffmpeg had failed while the files were perfectly created.
> - Writing into `D:\Medios\` touches the user's disk: **authorization was asked
>   for first**, and the files were deleted afterwards.

### 15.3 Bug 12 — when the HTTP status lies (200 = login wall)

With the user's **real** links, the first inbox item showed:

```
✅ DISPONIBLE
Inicia sesión o regístrate para verlo
```

The badge contradicting itself, in the **most frequent** case of this inbox
(most links are Facebook and Instagram).

> - **Cause:** Facebook answers **HTTP 200** while serving its login screen. The
>   mapping went by HTTP status, and 200 means "I returned you a page", not "I
>   returned you the page you asked for".
> - **Fix:** `LinkPreviewMapper.LooksLikeLoginWall(title)` — the **title** is
>   inspected, and it must be short (≤120 characters) so a legitimate article
>   about logging in is not flagged.
> - **It is a heuristic and it is admitted as such** in the snapshot: if Facebook
>   changes that wording, those links will read ✅ again until the phrase is added.
> - **Lesson:** a 2xx status does not guarantee the content is the one requested.
>   With platforms that do not use 401/403, you have to look at *what* came back.
> - **It only appeared while running against real data.** The three test links
>   (YouTube, MDN) worked perfectly: none of them was Facebook.

### 15.4 Bug 13 — two React siblings sharing a `key`

The browser console kept printing, while browsing the inbox:

```
Encountered two children with the same key, `%s`.  2112
```

> - **Cause:** `MediaPreview` already used `key={current.id}`, and the new
>   `LinkPreviewPanel` was added **inside the same `Stack`** with that very key.
>   Keys must be unique **among siblings**, and these two were siblings.
> - **Fix:** `key={`preview-${current.id}`}` — prefixed.
> - **Verification trap:** after fixing it, the console **still showed the same
>   errors**: they were the buffer accumulated from before the fix. It was
>   confirmed by instrumenting `console.error` to count only the **new** ones:

```js
window.__dup = []; const orig = console.error;
console.error = function (...a) {
  if (String(a[0]).includes('same key')) window.__dup.push(a.slice(1).join(' '));
  return orig.apply(this, a);
};
// …browse several items…
window.__dup.length   // 0 = actually fixed
```

> - **Lesson:** "the console shows the error" and "the error is still happening"
>   are not the same thing. With an accumulated buffer, separate the old from the
>   new before calling something fixed — or broken.

### 15.5 Cleanup: identify by exact value, never by a guessed id

```powershell
$inbox = Invoke-RestMethod -Uri "http://localhost:5058/api/inbox" -Headers $H
$test = $inbox | Where-Object {
  $_.name -like "``[TEST``]*" -or $_.url -eq "https://www.youtube.com/watch?v=dQw4w9WgXcQ" }
foreach ($t in $test) { Invoke-RestMethod -Uri "http://localhost:5058/api/items/$($t.id)" -Method Delete -Headers $H }
```

> - Filtering is by **exact URL** and by the `[TEST]` prefix, and only then does
>   the id come out. Never the other way round.
> - **The proof that cleanup worked** is the count: the inbox went back to
>   **1,999**, exactly the number from before the tests.

---

## Phase 16 — Publication prep (portfolio)

December 2026. No new features: get the repository ready to go public without
leaking anything. See [ESTADO-DEL-SISTEMA §7](ESTADO-DEL-SISTEMA.en.md).

### 16.1 Review the WHOLE history, not just the current files

```bash
git log -p --all | grep -inE '^\+.*("key"|secret|password\s*[:=])'   # secrets
git log -p --all | grep -oiE '[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}' | sort | uniq -c   # emails
git log --all --format='%ae' | sort | uniq -c                         # commit authors
git log --all --name-only --format= | grep -iE '\.db|espacios\.json'  # was any data committed?
```

> - A file deleted today **is still in the history**: that is why the search runs
>   over `git log -p --all` and not over the folder.
> - Result: the JWT key in `appsettings.json` (since the first commit), the
>   personal email in 13 of 14 commits and two sample passwords in this document.
>   No database ever entered the repo.

### 16.2 JWT key to *user secrets*

```powershell
cd backend\MediaOrganizer.API
dotnet user-secrets init                       # adds UserSecretsId to the .csproj
dotnet user-secrets set "Jwt:Key" "<random key of 32+ characters>"
dotnet user-secrets list
```

> - *User secrets* stores the key in the Windows profile, outside the repo, and in
>   Development mode it overrides the one in `appsettings.json`, which stays as a
>   placeholder.

### 16.3 Dependencies with known vulnerabilities

```powershell
cd frontend ; npm audit ; npm audit fix          # no --force: no major version bumps
cd backend  ; dotnet list MediaOrganizer.slnx package --vulnerable --include-transitive
```

> - The SQLite one came in **transitively** (EF Core 8.0.11 → SQLitePCLRaw 2.1.6).
>   It was fixed with an explicit `PackageReference` to
>   `SQLitePCLRaw.bundle_e_sqlite3` 2.1.14, which wins over the transitive version
>   without changing EF Core.

### 16.4 Test project

```powershell
cd backend
dotnet new xunit -n MediaOrganizer.Tests -o MediaOrganizer.Tests
dotnet sln MediaOrganizer.slnx add MediaOrganizer.Tests\MediaOrganizer.Tests.csproj
dotnet test MediaOrganizer.slnx
```

> - **Bug:** `dotnet new xunit --framework net8.0` fails with SDK 10 (the template
>   no longer offers net8.0). It was created with the default and changed by hand
>   to `net8.0` + `RollForward=LatestMajor`, like the API.

### 16.5 Verify without touching the real data

```bash
dotnet run --no-build -- "--Workspaces:RegistryPath=$D/espacios.json" "--Workspaces:DbFolder=$D/espacios" \
  "--ConnectionStrings:Default=Data Source=$D/demo.db" "--Downloads:TempPath=$D/tmp"
```

> - **Finding:** this folder's `espacios.json` points the "videos" workspace to
>   `D:\Organizador\...\videos.db`, **another copy** of the project with newer
>   data. Starting the backend as is would have run migrations against that
>   database. Configuration options can be overridden on the command line, so the
>   backend started with its own registry, database and temp folder, in a
>   throwaway folder.
> - With that, the login with the new key, the `..` category (400), and the
>   preview and download with the new yt-dlp arguments were tested over HTTP.
> - **Known bug, again:** creating the "Música" category with `curl` from Git Bash
>   returned 400: the Windows terminal breaks accents and emojis before sending
>   them. The data was seeded with a Node script (UTF-8 without trouble).

### 16.6 Screenshots for the README

```powershell
chrome.exe --headless=new --user-data-dir=<temporary profile> --hide-scrollbars `
  --window-size=1440,900 --virtual-time-budget=20000 `
  --screenshot=inbox.png http://localhost:5173/
```

> - **Bug:** driving Chrome over the DevTools protocol produced blank screenshots,
>   or the login screen, depending on timing. `--screenshot` with
>   `--virtual-time-budget` waits for the page to finish loading and was stable on
>   the first try.
> - The session was already in the temporary profile's `localStorage`; the user's
>   Chrome was not touched.

### 16.7 Export copy with a clean history

```powershell
.\scripts\exportar-portafolio.ps1        # generates ..\Organizador-portafolio
gitleaks git ..\Organizador-portafolio   # the script already runs it at the end
```

> - The working repo is **not pushed**: a branch carries the full history, with
>   whatever secrets it holds. The script clones, rewrites with `git-filter-repo`
>   (JWT key → placeholder, author → noreply email) and verifies.
> - The rewrite is **deterministic**: same commits, same hashes. When the copy is
>   regenerated, the push only adds the new commits, without `--force`.

---

## Utility and cleanup commands

These appeared between phases to restart processes or clean up test data.

```powershell
Get-Process -Name "MediaOrganizer.API" -ErrorAction SilentlyContinue | Stop-Process -Force
```

> - `Get-Process -Name "..."` → finds the running **process** with that name (the API running).
> - `| Stop-Process -Force` → **stops** it forcefully. It was used to free port 5058 and the `.db` file before rebuilding or restarting.
> - `-ErrorAction SilentlyContinue` → if the process was not running, it does not complain.

```powershell
Remove-Item "D:\Organizador\backend\MediaOrganizer.API\organizador.db*" -Force -ErrorAction SilentlyContinue
```

> - Deletes the **test database** (and its `-wal`/`-shm` auxiliary files, hence the trailing `*`).
> - **Why:** to "reset" the app to zero. The files already organized on disk are **not** touched; only the metadata record is discarded. On the next startup, the migration recreates the DB empty.

```powershell
New-Item -ItemType File -Path iniciar.bat   # (an example of the kind of utilities)
```

*(Note: the test `curl` commands and some cleanup `rm`/`ls` were run in the Bash interpreter, not in PowerShell; they were included above where they were relevant.)*

---

## Summary table of commands

| Command | What it is for |
|---|---|
| `dotnet --version` · `--list-sdks` · `--list-runtimes` | See the installed .NET versions |
| `node --version` · `npm --version` | See the Node/npm versions |
| `dotnet new sln -n <name>` | Create a solution (a project container) |
| `dotnet new classlib -n <name>` | Create a class library (a layer) |
| `dotnet new webapi --use-controllers` | Create the web API project |
| `dotnet sln add <projects>` | Link projects to the solution |
| `dotnet restore` | Download the declared NuGet packages |
| `dotnet build` | Build the solution |
| `dotnet run --no-build` | Run the API (without rebuilding) |
| `dotnet new tool-manifest` | Register the project's local tools |
| `dotnet tool install dotnet-ef --version 8.0.11` | Install EF Core Tools |
| `dotnet ef migrations add <name>` | Generate a migration (the schema blueprint) |
| `dotnet ef migrations script <from> <to> -o file.sql` | Generate the migration's SQL (to review or deploy) |
| `dotnet ef database update` | Apply migrations to the DB |
| `npm create vite@latest <folder> -- --template react-ts` | Generate a React+TS project |
| `npm install` | Install the `package.json` dependencies |
| `npm install <package>` | Add a dependency (runtime) |
| `npm install -D <package>` | Add a development dependency |
| `npm run dev` | The frontend's development server |
| `npm run build` | Build the frontend for production |
| `Get-ChildItem` | List files (ls/dir) |
| `New-Item -ItemType Directory -Force` | Create a folder (mkdir -p) |
| `Remove-Item -Force -ErrorAction SilentlyContinue` | Delete files without failing if they do not exist |
| `Get-Process \| Stop-Process -Force` | Stop a running process |

### PowerShell syntax pieces that keep coming up

| Symbol / option | Meaning |
|---|---|
| `;` | Chains commands on one line (always runs the next one) |
| `\|` | Pipe: passes one command's output as the next one's input |
| `$env:NAME = 'value'` | Read/define an environment variable |
| `2>&1` | Merge the error stream into the output one (to filter them together) |
| `\| Select-Object -Last N` | Keep the last N lines (like `tail`) |
| `\| Out-Null` | Discard the output (silence it) |
| `-Force` | Force the action without asking / without failing if it already exists |
| `-ErrorAction SilentlyContinue` | Ignore errors and carry on |
| `$_` | "The current element" inside a `ForEach-Object` |

---

## Day-to-day commands

To **use** the already-built app you only need these, in two terminals:

```powershell
# Terminal 1 — Backend
cd D:\Organizador\backend\MediaOrganizer.API
dotnet run

# Terminal 2 — Frontend
cd D:\Organizador\frontend
npm run dev
```

And occasionally:

```powershell
# Reset the database (the organized files are NOT deleted)
Remove-Item D:\Organizador\backend\MediaOrganizer.API\organizador.db* -Force

# After cloning the project on another PC: restore tools and dependencies
cd D:\Organizador\backend ; dotnet tool restore ; dotnet restore
cd D:\Organizador\frontend ; npm install

# Create a new migration after changing an entity
cd D:\Organizador\backend
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add ChangeName --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
```

> - `cd` → *change directory*, changes the terminal's current folder.
> - `dotnet tool restore` → reinstalls the local tools listed in `dotnet-tools.json` (which is why that file is versioned in the repo).
