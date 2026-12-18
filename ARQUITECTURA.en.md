# 🏛️ ARCHITECTURE — Diagrams and explanation of the architecture

> 🇪🇸 Versión en español: [ARQUITECTURA.md](ARQUITECTURA.md)
>
> 🔤 **v1.10 note.** Sections **1–9 describe the system as it is today** (English names). Sections **10–14 are history** and keep the names of their time on purpose; the mapping table is in the [GUIA-TECNICA](GUIA-TECNICA.en.md#whats-new-in-v110--es--en-rename).

> **How to view the diagrams.** They are written in **Mermaid** (text that turns into a diagram). They render:
> - on **GitHub** (automatically when you open the `.md`),
> - in **VS Code** with the *Markdown Preview Mermaid Support* extension,
> - or by pasting the block into **https://mermaid.live**.
>
> If you open the file in Notepad you will see the diagram's text; that is why each one is followed by an explanation in words.

---

## Index

1. [Quick answer: monolith or microservices?](#1-quick-answer-monolith-or-microservices)
2. [Diagram 1 — Global view (how everything is deployed and communicates)](#2-diagram-1--global-view)
3. [Diagram 2 — Backend architecture (Clean Architecture)](#3-diagram-2--backend-architecture-clean-architecture)
4. [Diagram 3 — Flow of a request in the backend](#4-diagram-3--flow-of-a-request-in-the-backend)
5. [Diagram 4 — Frontend architecture (by features)](#5-diagram-4--frontend-architecture-by-features)
6. [Diagram 5 — Data flow inside a feature](#6-diagram-5--data-flow-inside-a-feature)
7. [Diagram 6 — Front ↔ back communication (full sequence)](#7-diagram-6--front--back-communication-full-sequence)
8. [Diagram 7 — Authentication with JWT](#8-diagram-7--authentication-with-jwt)
9. [Table of elements and their responsibility](#9-table-of-elements-and-their-responsibility)
10. [🆕 v1.1 changes — how the architecture absorbed three new features](#10-v11-changes--how-the-architecture-absorbed-three-new-features)
11. [🆕 v1.2 changes — duplicates and the first background process](#11-v12-changes--duplicates-and-the-first-background-process)
12. [🆕 v1.3 changes — publication date: reuse instead of add](#12-v13-changes--publication-date-reuse-instead-of-add)
13. [🆕 v1.4 changes — the file's complete lifecycle](#13-v14-changes--the-files-complete-lifecycle)
14. [🆕 v1.5 changes — workspaces: the connection stops being constant](#14-v15-changes--workspaces-the-connection-stops-being-constant)
15. [🔤 v1.10 changes — the rename that crossed all four layers](#15-v110-changes--the-rename-that-crossed-all-four-layers)

---

## 1. Quick answer: monolith or microservices?

**What was built is a _modular monolith_ with a decoupled frontend. It is NOT microservices.** It is worth understanding the difference well, because the original spec said "microservice" and there is a nuance here.

| | **Monolith** (what you have) | **Microservices** |
|---|---|---|
| Deployable units | **One** (the Web API) | **Many**, independent |
| Internal communication | In-memory method calls | Network (HTTP/queues) between services |
| Database | One | Usually one per service |
| Started with | One command (`dotnet run`) | An orchestrator (Docker/Kubernetes…) |
| Operational complexity | Low | High (network, partial failures, versions) |

**Why is a monolith the right decision here (and not a defect)?**
- The app is **local, single-user, for one PC**. Microservices solve problems of *scale* and of *large teams deploying separately* — none of that applies.
- The PRD requires **"a single command to start the app"** and **local-first**. A monolith meets that; microservices would contradict it (several processes, network, orchestration).
- Splitting this into services would add network latency, distributed failures and complexity, **with no benefit at all**.

**So where does the word "microservice" come from?** The backend is **a small, focused service**, and inside it is **heavily modularized** with *Clean Architecture* (4 separate layers). That gives it several **advantages associated with microservices** — separation of concerns, testability, being able to change one piece without touching the others — **but without the cost of the network**. It is the best of both worlds for this case: it is usually called a **"modular monolith"**.

> 💡 **To study:** "Clean Architecture" (how it is organized inside) is one thing; "monolith vs microservices" (how many deployable units there are) is a different one. You can have a monolith with Clean Architecture (this case) or microservices each with Clean Architecture. They are not the same.

The **frontend** is a **SPA (Single Page Application)** served separately by Vite. Backend and frontend are **decoupled**: they communicate only over HTTP/JSON. That *is* a real separation (two processes), but it is the classic *client/server* split, not microservices.

---

## 2. Diagram 1 — Global view

How everything is deployed and communicates, running on your PC.

```mermaid
flowchart LR
    subgraph PC["🖥️ Your PC (Windows) — all local"]
        subgraph Browser["🌐 Browser · localhost:5173"]
            SPA["React SPA (Vite)<br/>Mantine · axios · react-router"]
        end
        subgraph Proc["⚙️ Backend process · localhost:5058"]
            API["ASP.NET Core Web API<br/><b>1 single service = monolith</b>"]
        end
        DB[("🗄️ SQLite<br/>organizador.db")]
        FS["📁 Real folders<br/>Inbox · Organized"]
    end

    SPA -->|"HTTP + JSON<br/>(JWT token in the header)"| API
    API -->|"reads/writes metadata<br/>(EF Core)"| DB
    API -->|"moves/reads files<br/>(System.IO)"| FS
    API -->|"video/image streaming"| SPA
```

**What it shows.** Three pieces on your machine: the **browser** (interface), the **backend process** (the only deployable unit — hence "monolith"), and two **data sources**: the SQLite DB (metadata) and the disk (the real files). The browser never touches the DB or the disk directly: **everything goes through the API**. That is the security boundary and the reason the app needs a real backend (browser "artifacts" cannot move files).

**Why like this.** The PRD requires real file system access → a backend is needed. Local-first → everything on `localhost`, no cloud. The disk is the source of truth for the files and the DB stores only metadata (if the DB is lost, the files are still organized).

---

## 3. Diagram 2 — Backend architecture (Clean Architecture)

The backend is split into **4 layers**. The golden rule: **dependency arrows always point inwards**, towards the core (Domain). The core knows nothing about the outside.

```mermaid
flowchart TB
    subgraph API["🔵 API — outer layer (HTTP)"]
        A1["Controllers · Middleware · Program.cs<br/>JWT · Swagger · CORS"]
    end
    subgraph INFRA["🟢 Infrastructure — technical details"]
        I1["AppDbContext (EF Core) · Repositories<br/>FileSystemService · JwtTokenGenerator · PBKDF2"]
    end
    subgraph APP["🟡 Application — use cases"]
        P1["Services · DTOs · Validators<br/>Interfaces (IFileSystemService, IUnitOfWork...)"]
    end
    subgraph DOM["🔴 Domain — the business core"]
        D1["Entities · Enums<br/>Repository interfaces"]
    end

    API --> APP
    API --> INFRA
    INFRA --> APP
    APP --> DOM
    INFRA -. "implements the interfaces<br/>declared in Domain/Application" .-> DOM
```

**How to read the layers (from the inside out):**

| Layer | Contains | Depends on | Rule |
|---|---|---|---|
| 🔴 **Domain** | Entities (`MediaItem`, `Category`, `User`), enums, repository interfaces | **Nothing** | Zero external packages. It is pure business. |
| 🟡 **Application** | Services (use cases), DTOs, validators, service **interfaces** (`IFileSystemService`, `IJwtTokenGenerator`) | Domain only | Defines *what* the app does, not *how*. |
| 🟢 **Infrastructure** | EF Core + SQLite, disk access, JWT, hashing | Application (and Domain) | *Implements* the interfaces. The "details" live here. |
| 🔵 **API** | Controllers, middleware, `Program.cs` | All of them | The HTTP door. Assembles everything (composition root). |

**The key trick — Dependency Inversion (the "D" in SOLID):** look at the dotted arrow. Infrastructure *implements* interfaces that are declared **further inside** (in Application/Domain). That is why `MediaItemService` (Application) can use `IFileSystemService` without knowing that Windows' `System.IO` is behind it. Result: you can swap SQLite for another DB, or the deletion mode, **touching only Infrastructure**, without the business noticing.

**Why like this.** It isolates the business logic from the frameworks. The PRD's most delicate rule ("move the file first, write the DB after, revert if it fails") lives in Application against interfaces → it is **testable without a real DB or disk**.

---

## 4. Diagram 3 — Flow of a request in the backend

What an HTTP request goes through from the moment it enters until it touches the data. The pipeline order matters.

```mermaid
flowchart LR
    Cliente["🌐 Client<br/>(browser)"]
    MW["🛡️ Exception<br/>Middleware"]
    AUTH["🔑 JWT<br/>authentication"]
    CTRL["🎮 Controller"]
    SVC["⚙️ Service<br/>(Application)"]
    REPO["📚 IUnitOfWork /<br/>IRepository"]
    IFS["💾 IFileSystem<br/>Service"]
    EF["EF Core"]
    DB[("🗄️ SQLite")]
    DISK["📁 Disk"]

    Cliente -->|"HTTP + JWT"| MW
    MW --> AUTH
    AUTH -->|"[Authorize] OK"| CTRL
    CTRL --> SVC
    SVC --> REPO
    SVC --> IFS
    REPO --> EF --> DB
    IFS --> DISK
    SVC -.->|"DTO (JSON response)"| Cliente
```

**The path, step by step:**
1. **ExceptionMiddleware** wraps everything in a try/catch: any error is translated into a clean HTTP code (404/409/500) in a single place.
2. **JWT authentication** validates the token; if the endpoint has `[Authorize]` and there is no valid token → **401** before reaching the controller.
3. **Controller** (a thin layer): receives the HTTP, calls the service, returns the result. It has no business logic.
4. **Service** (Application): orchestrates the use case. It talks to data **only through interfaces** (`IUnitOfWork`, `IFileSystemService`).
5. **Infrastructure** executes the concrete part: EF Core translates to SQL against SQLite; `FileSystemService` moves/reads files.
6. The response comes back as a **DTO** serialized to JSON (never the DB entity directly).

**Why like this.** Every link has a single responsibility. Security (JWT) and errors (middleware) are cross-cutting and solved once, not in each controller.

---

## 5. Diagram 4 — Frontend architecture (by features)

The frontend is organized **by functionality** (feature folders), not by file type. Each feature groups its page, its hook, its service and its types.

```mermaid
flowchart TB
    MAIN["main.tsx<br/>MantineProvider · BrowserRouter · AuthProvider"]
    APP["App.tsx<br/>(route definitions)"]
    PROT["ProtectedRoute<br/>(is there a session?)"]
    LAYOUT["Layout<br/>(navigation bar + Outlet)"]

    MAIN --> APP
    APP --> PROT
    PROT --> LAYOUT

    subgraph FEATURES["📂 features/ — each one is self-contained"]
        AUTH["auth/<br/>Context · hooks · Login · Register"]
        INBOX["inbox/<br/>Page · useInbox · service"]
        LINKS["links/<br/>Page · service"]
        BIB["library/<br/>Page · useLibrary · service"]
        CAT["categories/<br/>Page · useCategories · service"]
        CFG["settings/<br/>Page · service"]
    end

    LAYOUT --> FEATURES

    subgraph SHARED["🔧 Cross-cutting (used by several features)"]
        COMP["components/<br/>StarRating · MediaPreview · Layout"]
        LIB["lib/apiClient.ts<br/>(axios + interceptors)"]
        TYPES["types.ts<br/>(types mirroring the DTOs)"]
    end

    FEATURES --> SHARED
```

**What it shows.** At the top, the "wiring" (providers and router). In the middle, the independent **features**. At the bottom, the **shared** parts: reusable components, the central API client and the types. A feature only "promotes" something to `components/`/`lib/` when two or more use it (that is how `StarRating` and `MediaPreview` got there).

**Why like this.** To work on "links" you open a single folder; deleting a feature means deleting its folder. The alternative (global `components/`, `hooks/`, `services/` folders) scatters each piece of functionality across the whole tree. This scales better as the app grows.

---

## 6. Diagram 5 — Data flow inside a feature

The pattern repeated in every feature: **the logic goes down in layers**, just like the backend but in miniature.

```mermaid
flowchart LR
    PAGE["🖼️ Component/Page<br/>(only renders)"]
    HOOK["🪝 custom hook<br/>(useInbox, useLibrary)"]
    SVC["📡 service<br/>(inboxService)"]
    AX["🔌 apiClient<br/>(central axios)"]
    API["backend"]

    PAGE -->|"uses"| HOOK
    HOOK -->|"calls"| SVC
    SVC -->|"requests"| AX
    AX -->|"the interceptor adds<br/>the JWT token"| API
    API -.->|"typed JSON"| PAGE
```

**Separation of concerns in the frontend:**
- **Page / component:** only paints the interface and captures events. Almost no logic.
- **Custom hook:** holds the state and the mechanics (e.g. `useInbox` manages the review queue: current item, advance, skip). Reusable and testable on its own.
- **Service:** that feature's typed HTTP calls. Nobody uses axios directly.
- **apiClient:** a single axios instance with **interceptors** that put the JWT on every request and handle the 401 (expired session) in one place.

**Why like this.** It is the backend's principle again (one responsibility per layer). Changing the UI does not touch the logic; changing an HTTP call does not touch the components.

---

## 7. Diagram 6 — Front ↔ back communication (full sequence)

The richest real case: **classifying a video** (assigning a category and moving it). It shows how the JWT and the DTOs travel, and the "move first, save after" rule.

```mermaid
sequenceDiagram
    actor U as 👤 User
    participant UI as InboxPage
    participant H as useInbox
    participant S as inboxService
    participant AX as apiClient (axios)
    participant C as ItemsController
    participant SV as MediaItemService
    participant FS as FileSystemService
    participant DB as SQLite

    U->>UI: clicks "✔ Clasificar y mover"
    UI->>H: classify(id, categoryId, stars)
    H->>S: classify(...)
    S->>AX: POST /api/items/{id}/classify
    Note over AX: the interceptor adds<br/>Authorization: Bearer <JWT>
    AX->>C: HTTP POST + JSON (DTO)
    C->>SV: ClassifyAsync(id, request)
    SV->>FS: MoveFile (1st the disk)
    FS-->>SV: final path (renames on collision)
    SV->>DB: save metadata (2nd the DB)
    DB-->>SV: ok
    SV-->>C: MediaItemDto
    C-->>AX: 200 OK + JSON
    AX-->>UI: classified item
    UI->>UI: removes it from the queue and advances
```

**What this diagram teaches:**
- **The JWT is automatic:** the axios interceptor adds it; no component deals with authentication.
- **DTOs both ways:** a request DTO goes out (category + stars), a response DTO comes back (the updated item). The raw DB entity never travels.
- **Atomic move (PRD 8.4):** the `disk → DB` order is deliberate. If there is a name clash when moving, it is renamed (`archivo (2).mp4`); if the DB failed after moving, the service reverts the move. A file is never overwritten or lost.
- **The UI reacts:** on receiving the OK, the hook removes the item from the queue and advances — the PRD's review flow.

---

## 8. Diagram 7 — Authentication with JWT

How the session is obtained and how it is used afterwards on every request.

```mermaid
sequenceDiagram
    actor U as 👤 User
    participant UI as LoginPage
    participant CTX as AuthContext
    participant API as AuthController
    participant H as PasswordHasher
    participant J as JwtTokenGenerator

    U->>UI: email + password
    UI->>CTX: login(email, password)
    CTX->>API: POST /api/auth/login
    API->>H: Verify(password, stored hash)
    H-->>API: ✔ matches
    API->>J: GenerateToken(user)
    J-->>API: signed JWT (expires in 8 h)
    API-->>CTX: { token, email }
    CTX->>CTX: stores the token in localStorage
    Note over CTX,API: From here on, every request carries<br/>"Authorization: Bearer <JWT>" (interceptor)<br/>and the backend validates the signature in [Authorize]
```

**Key points:**
- The password is **never** stored in plain text: it is compared against a salted **PBKDF2 hash** (irreversible).
- The **JWT** is a token signed with the server's key: it carries the user's id/email and an expiry. The server **stores no sessions** (*stateless* authentication): it validates the token mathematically on every request.
- The token is stored in `localStorage`, so the session **survives a page reload**. If it expires or is invalid, the response interceptor sends you to the login.

**Why like this.** The original PRD excluded authentication from v1; it was included on explicit request for educational purposes. JWT is the de facto standard for APIs and fits a SPA (no server cookies, no state).

> Since v1.10 the token also carries a **`workspace`** claim: a token from one workspace is rejected in another (see §14).

---

## 9. Table of elements and their responsibility

A quick reference for each piece and which diagram it appears in.

### Backend

| Element | Layer | Responsibility |
|---|---|---|
| `Program.cs` | API | Composition root: registers DI, JWT, Swagger, CORS and builds the pipeline |
| `*Controller` | API | Translate HTTP ↔ service calls (thin layer) |
| `ExceptionHandlingMiddleware` | API | Turn exceptions into HTTP codes in one place |
| `*Service` | Application | Business logic (use cases) |
| DTOs | Application | Input/output objects (they isolate the entities) |
| Validators (FluentValidation) | Application | Declarative validation rules |
| Interfaces (`IFileSystemService`…) | Application | Contracts that Infrastructure implements |
| Entities / Enums | Domain | Pure business model |
| `AppDbContext` + Repositories | Infrastructure | Data access with EF Core → SQLite |
| `FileSystemService` | Infrastructure | Move/read/delete files, Windows Recycle Bin |
| `JwtTokenGenerator` / `Pbkdf2PasswordHasher` | Infrastructure | Issue tokens / hash passwords |

### Frontend

| Element | Location | Responsibility |
|---|---|---|
| `main.tsx` | root | Mount the providers (Mantine, Router, Auth) |
| `App.tsx` | root | Define public and protected routes |
| `ProtectedRoute` | features/auth | Block routes without a session |
| `AuthContext` / `useAuth` | features/auth | Global session state |
| `*Page` | each feature | Render the interface |
| `use*` (custom hooks) | each feature | Reusable state and logic |
| `*Service` | each feature | Typed HTTP calls |
| `lib/apiClient.ts` | cross-cutting | Central axios + JWT interceptors |
| `components/` | cross-cutting | Reusable UI (StarRating, MediaPreview, Layout) |
| `types.ts` | cross-cutting | Types mirroring the backend DTOs |

---

## 10. v1.1 changes — how the architecture absorbed three new features

*Section added in July 2026, when implementing the PRDs for hybrid description, extended search and link→video (in `docs/prd/`). Documented as an addition: everything above still holds.*

> 🔤 The names in this section are the v1.1 ones (Spanish). See the mapping table in the [GUIA-TECNICA](GUIA-TECNICA.en.md#whats-new-in-v110--es--en-rename).

**The most important study lesson of v1.1:** the three features landed **without changing the structure** of diagrams 1–5. No layers were added and no responsibilities moved; only pieces were added *inside* each existing layer. That is exactly what Clean Architecture promises: the cost of a new feature is proportional to the feature, not to the size of the system.

### 10.1 Diagram 8 — What was added to each layer (v1.1)

```mermaid
flowchart TB
    subgraph API["🔵 API"]
        A["+ EtiquetasController<br/>+ PUT items/{id}/descripcion<br/>+ POST items/{id}/convertir-a-video (multipart)"]
    end
    subgraph APP["🟡 Application"]
        B["+ EtiquetaService (syncs hashtags↔tags)<br/>+ HashtagExtractor (regex)<br/>~ BibliotecaService (parses #tags and AND terms)<br/>~ MediaItemService (+ConvertirLinkAVideo, +ActualizarDescripcion)"]
    end
    subgraph DOM["🔴 Domain"]
        C["+ Etiqueta · ItemEtiqueta (N:M)<br/>+ CampoCategoria · ItemValorCampo (phase 2, no UI)<br/>+ TextoNormalizador<br/>~ MediaItem (+Descripcion, +UrlOrigen, +shadow columns)"]
    end
    subgraph INFRA["🟢 Infrastructure"]
        D["+ EtiquetaRepository<br/>~ AppDbContext (SaveChanges override: normalization)<br/>~ FileSystemService (+GuardarStreamAsync)<br/>+ DescripcionEtiquetasYConversionLinks migration"]
    end
    subgraph FRONT["⚛️ Frontend"]
        E["+ DescripcionInput (hashtags + Web Speech dictation)<br/>+ TextoResaltado · + lib/itemsApi<br/>~ Inbox/Links (attach video) · ~ Biblioteca (live search)"]
    end

    API --> APP --> DOM
    INFRA --> APP
    FRONT -->|HTTP| API
```

**How to read it:** `+` = new piece, `~` = existing piece extended. Note that the new entities are in Domain, their contracts in Domain/Application and their implementations in Infrastructure — each thing in the layer it belongs to according to the rules of diagrams 2 and 3.

### 10.2 Diagram 9 — Data model after v1.1

```mermaid
erDiagram
    CATEGORIA ||--o{ MEDIA_ITEM : "classifies"
    MEDIA_ITEM ||--o{ ITEM_ETIQUETA : ""
    ETIQUETA ||--o{ ITEM_ETIQUETA : ""
    CATEGORIA ||--o{ CAMPO_CATEGORIA : "phase 2 (no UI)"
    MEDIA_ITEM ||--o{ ITEM_VALOR_CAMPO : "phase 2 (no UI)"
    CAMPO_CATEGORIA ||--o{ ITEM_VALOR_CAMPO : ""

    MEDIA_ITEM {
        int Id PK
        string Tipo "video|imagen|link|archivo"
        string Nombre
        string Descripcion "v1.1: text with inline #tags"
        string DescripcionNormalizada "v1.1: shadow for search"
        string NombreNormalizado "v1.1: shadow for search"
        string UrlOrigen "v1.1: URL if it was born a link"
    }
    ETIQUETA {
        int Id PK
        string Nombre UK "normalized: rapido"
        string Display "as typed: Rápido"
    }
    ITEM_ETIQUETA {
        int ItemId PK
        int EtiquetaId PK
    }
```

**Decisions visible here:** the N:M items↔tags relation with an explicit join table; the normalized "shadow" columns because SQLite cannot strip accents in SQL (the DbContext's `SaveChangesAsync` maintains them automatically); and the phase 2 tables created in advance **at the PRD's request** (RF-F09: "do not migrate later") but with no UI at all — they are drawn with an "unused" line.

### 10.3 Diagram 10 — Sequence: converting a link into a video (RF-L04)

```mermaid
sequenceDiagram
    actor U as 👤 User
    participant UI as Inbox/Links Page
    participant AX as apiClient (axios)
    participant C as ItemsController
    participant SV as MediaItemService
    participant FS as FileSystemService
    participant DB as SQLite

    Note over U: saw the link, downloaded the video<br/>on their own (Downloads)
    U->>UI: "🎬 Agregar video" + picks a file
    UI->>UI: preview with URL.createObjectURL<br/>(local: NOTHING uploaded yet)
    U->>UI: category + stars + description → Confirm
    UI->>AX: POST /items/{id}/convertir-a-video<br/>(multipart: file + fields)
    AX->>C: HTTP + JWT
    C->>SV: ConvertirLinkAVideoAsync(stream, ...)
    SV->>FS: 1st GuardarStreamAsync → the category folder<br/>(collision → "nombre (2).mp4")
    SV->>DB: 2nd type link→video · UrlOrigen=Url · Url=null<br/>+ classification + tags
    alt the DB fails
        SV->>FS: delete the written copy<br/>(the link is left intact)
    end
    SV-->>UI: MediaItemDto (type: video, urlOrigen visible)
```

**What it teaches:** the preview is local (if the user cancels, the transfer *never existed* — the edge case's atomicity comes free from the design); the server repeats the "disk first, DB after, revert if it fails" pattern from the main PRD's 8.4; and the link→video traceability lives in `UrlOrigen` (a single convention: `Url` is cleared).

### 10.4 Is it still a monolith? Yes — and v1.1 confirms it

The three features touched search, tags, files and the DB at once. With microservices that would have meant coordinating 3–4 services, versioning contracts between them and a distributed transaction for the link→video conversion. In the modular monolith it was: one migration, new services in their layers, and **a single local transaction** for the atomic operation. For a local single-user app, the decision from section 1 is revalidated.

---

## 11. v1.2 changes — duplicates and the first background process

*Section added in July 2026 when implementing the PRDs for duplicate links and direct download (in `docs/prd/`). Additive: everything above still holds.*

v1.2's architectural novelty is that the app runs, for the first time, **work that does not fit in an HTTP request**: a download can take minutes. That introduced two new pieces on the map: an **external process** (yt-dlp) and a **stateful service** that lives between requests.

### 11.1 Diagram 11 — The direct download, end to end

```mermaid
sequenceDiagram
    actor U as 👤 User
    participant UI as Inbox/Links Page
    participant HK as useDescargaVideo (hook)
    participant C as DescargasController
    participant DS as DescargaService<br/>(stateful SINGLETON)
    participant YT as yt-dlp.exe<br/>(external process, tools/)
    participant SV as MediaItemService<br/>(its own scope)
    participant FS as Disk

    U->>UI: category + ⬇ "Descargar y guardar"
    UI->>C: POST /api/descargas
    C->>DS: IniciarAsync(item, classification)
    DS-->>C: 202 Accepted (returns instantly)
    DS->>YT: launches the process (args: quality≤1080p,<br/>cap 500MB, output to descargas_tmp/guid/)

    loop every 600 ms while downloading
        HK->>C: GET /api/descargas/actual
        C->>DS: Status
        DS-->>HK: { phase: downloading, 43% }
        YT-->>DS: stdout "[download] 43%" (parsed)
    end

    alt success
        YT-->>DS: exit 0 + archivo.mp4
        DS->>SV: ConvertirLinkDesdeArchivoLocal (new scope)
        SV->>FS: MOVE tmp → Organizado/Categoría/
        SV-->>DS: MediaItemDto (type video, urlOrigen)
        DS-->>HK: { phase: success } → the UI advances
    else failure / cancel / 60s timeout without progress
        DS->>YT: Kill (process tree)
        DS->>FS: delete descargas_tmp/guid/
        DS-->>HK: { phase: error, message, reason }<br/>or a clean state if cancelled
        Note over UI: the link is left INTACT with the<br/>classification on screen (RF-D08)
    end
```

**What it teaches:** (1) the *start + polling* pattern — the request that starts it does not wait for the result; (2) the `DescargaService` singleton is legitimate because the PRD fixes "one download at a time", and it opens **its own scopes** to touch the DB (a singleton cannot capture the scoped DbContext); (3) failure is a first-class state with an exit to the manual flow, not an exception; (4) the final conversion **reuses** the v1.1 service — the new feature leaned on the previous one without duplicating it.

### 11.2 Where each piece landed (the same layers as always)

| New piece | Layer | Why there |
|---|---|---|
| `UrlNormalizador` | 🔴 Domain | Pure logic with no dependencies (used by Application and Infrastructure) |
| `UrlNormalizada` + UNIQUE index | 🔴/🟢 | The "each URL only once" rule lives all the way down in the DB (the PRD's safety net) |
| Dedup on input + cleanup + backfill | 🟡 Application | They are use cases (LinkService) |
| `IVideoDownloader` (contract) | 🟡 Application | An output port: Application does not know what yt-dlp is |
| `YtDlpDownloader` (Process) | 🟢 Infrastructure | A technical detail: external process, parsing, error mapping |
| `DescargaService` (state + watchdog) | 🟡 Application | Orchestrates the whole download→convert use case |
| `DescargasController` (202 + polling) | 🔵 API | The HTTP translation of the async pattern |
| `useDescargaVideo` | ⚛️ shared lib/ | Two features use it (inbox and links) → it is promoted to lib, the usual rule |
| yt-dlp.exe / ffmpeg.exe | 📦 `tools/` | Outside the layers: external binaries, inside the project (a consulted decision) |

---

## 12. v1.3 changes — publication date: reuse instead of add

*Section added when implementing the "Publication date" PRD (in `docs/prd/`). Additive.*

The lesson of v1.3 is how **little** had to be built from scratch. The feature needed: (a) querying a URL's metadata and (b) walking the inbox in the background. Both capabilities already existed in close forms — the yt-dlp engine (§11) and the download's singleton+polling pattern — so the feature was largely about **recombining existing pieces**.

```mermaid
flowchart LR
    subgraph Nuevo["Genuinely new"]
        MX["IMetadataExtractor + MetadataExtractor<br/>(yt-dlp --dump-json + Open Graph)"]
        BATCH["ActualizacionFechasService<br/>(batch with throttle)"]
        COL["FechaPublicacion +<br/>FechaPublicacionConsultada"]
    end
    subgraph Reutilizado["Reused as-is"]
        YT["yt-dlp.exe in tools/ (v1.2)"]
        PAT["singleton + polling pattern (v1.2)"]
        HK["frontend polling hook (v1.2)"]
    end
    MX -.uses.-> YT
    BATCH -.copies the pattern of.-> PAT
    BATCH --> MX
    HK -.template for.-> HKF["useActualizacionFechas"]
```

**Why it fits without friction:** v1.2's `IVideoDownloader` port had already proven the pattern "external process behind an interface that does not throw, but returns a typed result". `IMetadataExtractor` is the same mould for another yt-dlp operation. And the batch is `DescargaService` with a loop and a throttle `Task.Delay`. On the frontend, `useActualizacionFechas` is `useDescargaVideo` with a different endpoint. **When the architecture is good, the third similar feature costs half of what the first one did** — that is what you see here.

**A robustness nuance that came out while testing** (documented as a lesson): the first version did not link the batch's cancellation token with each query's timeout, so cancelling did not interrupt the link in flight and left an orphaned yt-dlp. It was fixed with `CreateLinkedTokenSource` + `Kill(entireProcessTree)` (see CONCEPTS §35). Testing for real — not just compiling — is what uncovers these things.

---

## 13. v1.4 changes — the file's complete lifecycle

*Section added when implementing the "Recursive inbox and app-owned trash" PRD (in `docs/prd/`). Additive.*

v1.4 added no new architectural pieces: it **deepened the file system layer**, which is the app's physical heart. With it, a file's lifecycle became complete and symmetric:

```mermaid
flowchart LR
    SUB["📂 Inbox\\sub\\folders\\<br/>(at any level)"]
    SCAN["RECURSIVE scan<br/>(AllDirectories + exclusions)"]
    CLAS["Classify"]
    ORG["📁 Organizado\\Category\\"]
    DEL["Delete"]
    PAP["🗑 _Para eliminar\\<br/>(the app's trash)"]
    WIN["♻️ Windows Recycle Bin"]
    USER["👤 manual deletion<br/>(Explorer)"]

    SUB --> SCAN --> CLAS --> ORG
    CLAS -. "empty subfolder<br/>→ removed (never the root)" .-> SUB
    ORG --> DEL
    SCAN --> DEL
    DEL -->|"MoverArchivo<br/>(anti-collision)"| PAP
    PAP -->|"'Vaciar' (optional)"| WIN
    PAP -->|"whenever the user wants"| USER
```

**Three design decisions visible here:**
1. **Deleting is just another move.** "Delete" reuses the same `MoverArchivo` as classifying (with its anti-collision rule); only the destination changes. The app **never** deletes permanently — the user controls the when, and "Vaciar" goes through the Windows Recycle Bin (recoverable) as a safety net.
2. **The empty-folder cleanup is cosmetic and goes last.** It runs after the DB is confirmed (a rollback still needs the source folder) and inside a try/catch that never breaks the main operation. Priorities: consistency first, aesthetics after.
3. **An invalid configuration is forbidden, not handled.** With recursive scanning, having the organized folder inside the inbox would be a re-scan loop; instead of filling the code with special cases, `ConfiguracionService` simply refuses to save it that way.

---

## 14. v1.5 changes — workspaces: the connection stops being constant

*Section added when implementing the "Workspaces" PRD (in `docs/prd/`). Additive.*

v1.5's structural novelty: **the DB stopped being a fixed startup value** and became state that changes at runtime. Each workspace is a complete library (DB + folders + user); an `espacios.json` registry decides which one is active and the `DbContext` resolves its connection **on every request**.

```mermaid
sequenceDiagram
    actor U as 👤 User
    participant L as LoginPage
    participant E as EspaciosController<br/>(anonymous)
    participant R as EspacioRegistro<br/>(espacios.json)
    participant M as MigradorBd
    participant DB2 as trabajo.db
    participant A as AuthController

    U->>L: opens the app
    L->>E: GET /api/espacios
    E-->>L: [Personal ✓, Trabajo]
    U->>L: picks "Trabajo"
    L->>E: POST /espacios/activar
    E->>R: Active = "Trabajo"
    E->>M: Migrate() + backfills on trabajo.db
    Note over R,DB2: from here, EVERY new request<br/>opens trabajo.db (DbContext per request)
    U->>L: Trabajo's credentials
    L->>A: POST /auth/login
    A-->>U: JWT with claim espacio="Trabajo"
    Note over A: a Personal token here → 401<br/>(OnTokenValidated compares the claim)
```

**Three ideas to study in this diagram:**
1. **Pick → activate → authenticate:** the workspace endpoints are anonymous (login needs them before the token), but they only manage the registry; the data still sits behind the JWT, now tied to its workspace by a claim.
2. **Connection per request:** `AddDbContext((sp, options) => ...)` turns "which DB do I use" from a constant into a function — hot-swapping the library comes from there, without touching any existing service.
3. **Application state vs. business state:** `espacios.json` cannot live in the DB (it is what chooses it). The full hierarchy became: disk = files, DB (per workspace) = metadata, app JSON = which workspace is active.

**And a healthy consequence of the architecture:** no business service (classify, search, download…) changed a single line — they all talk to a scoped `IUnitOfWork`/`DbContext`, and the connection behind it became dynamic without them noticing. Dependency inversion paying dividends again.

> 🔤 In v1.10 the claim was renamed from `espacio` to `workspace`. The mechanism is identical.

---

## 15. v1.10 changes — the rename that crossed all four layers

> Unlike v1.1–v1.5, this version **added no piece at all**: it changed the name of
> every one. What is interesting architecturally is *what it revealed*.

### What the rename made visible

A cross-cutting change is a good coupling test: it forces you to walk every boundary and see what synchronizes itself and what does not.

```mermaid
flowchart LR
    subgraph N["❌ They do NOT sync themselves (must be migrated by hand)"]
        direction TB
        DB[("SQLite<br/>table and column names<br/>+ enum VALUES as text")]
        CFG["appsettings.json · espacios.json<br/>keys ↔ Options properties"]
        TOK["JWT: 'workspace' claim<br/>localStorage: keys"]
    end
    subgraph S["✅ The compiler takes care of them"]
        direction TB
        BE["C# backend<br/>types, members, variables"]
        FE["TS frontend<br/>types and imports"]
    end
    subgraph P["⚠️ Nobody takes care of them"]
        direction TB
        JSON["JSON contract<br/>keys and values"]
        TXT["Comments and UI text<br/>(inside strings)"]
    end

    BE -.->|"HasConversion&lt;string&gt;"| DB
    BE -.->|"Options binding<br/>by NAME"| CFG
    BE -->|"serialization<br/>by NAME"| JSON
    JSON --> FE
    BE -.-> TOK

    style S fill:#1b4332,color:#fff
    style N fill:#5c1a1a,color:#fff
    style P fill:#5c4317,color:#fff
```

**The architectural lesson:** the dotted arrows are **couplings by name, not by type**. The compiler cannot see them. Each one was a potential bug:

| Boundary | What joins them | What happened in v1.10 |
|---|---|---|
| Code ↔ **DB** | `HasConversion<string>()` stores the enum's *member name* | 89 rows with `'Archivo'` would have blown up on read |
| Code ↔ **appsettings** | The Options Pattern binds by *property name* | `Jwt.ExpiracionHoras` had long since stopped binding to `ExpirationHours` and silently fell back to the default |
| Code ↔ **espacios.json** | Deserialization by *property name* | If started without migrating the file, the registry fell back to the *seed* and **lost the "videos" workspace** |
| Back ↔ **Front** | JSON serialization by *name* | A half-Spanish contract (`tipo`, `fase`, `disponible`) and values (`"descargando"`, `"obtenida"`) |
| Code ↔ **token/localStorage** | Keys and claims by *name* | Renaming them invalidates open sessions (accepted: one re-login) |

### Why the design helped

- **The pure policy was not affected.** `UrlNormalizer`, `TextNormalizer`,
  `HashtagExtractor` and `SupportedFormats` changed name and nothing else: having
  no I/O and no state, a rename cannot break them subtly.
- **The port/adapter contained the damage.** Renaming `MetadataStatus.Obtenida` →
  `Fetched` touched exactly two files: the interface in Application and its
  implementation in Infrastructure. The dependency rule did the rest.
- **What hurt was what crosses a boundary *by name*, not by type.** That is the
  coupling no architecture removes: it can only be documented (and now it is, in
  the table above).

---

## 16. v1.11 changes — a decorator, and extracting what already existed

*Section added while implementing the "Link previews and viewer layout" PRD. Additive.*

v1.11 added no layers and no migrations. The architecturally interesting part is
that **much of the work was moving code that already existed**, not writing it.

```mermaid
flowchart TB
    subgraph Extracted["Extracted from old classes (same logic, new home)"]
        CLS["YtDlpErrorClassifier<br/>(was private in YtDlpDownloader, v1.2)"]
        OGR["OpenGraphReader<br/>(was private in MetadataExtractor, v1.3)"]
    end
    subgraph New["Genuinely new"]
        MAP["LinkPreviewMapper<br/>(pure policy: which badge each failure earns)"]
        SVC["LinkPreviewService<br/>(use case)"]
        FET["LinkPreviewFetcher<br/>(orchestrates yt-dlp → Open Graph)"]
        CACHE["CachedLinkPreviewFetcher<br/>(DECORATOR)"]
    end
    DL["YtDlpDownloader (v1.2)"] --> CLS
    MX["MetadataExtractor (v1.3)"] --> OGR
    FET --> CLS
    FET --> OGR
    FET --> MAP
    CACHE -.wraps.-> FET
    SVC --> CACHE
```

**The decorator is the new piece of vocabulary.** `CachedLinkPreviewFetcher`
implements `ILinkPreviewFetcher` **and** wraps another `ILinkPreviewFetcher`.
`LinkPreviewService` asks for the interface and never knows whether the answer
came from the network or from an in-memory dictionary. Practical consequence:
`LinkPreviewFetcher` has not a single line of caching, and **removing the cache
means deleting one line from the DI registration** — not editing the service
that does the querying.

**Why extract instead of copy.** The preview needed two things that already
existed, buried as private methods: the yt-dlp error table (v1.2) and the
meta-tag GET (v1.3). Copying them would have created two truths that drift apart
the first time a platform changes a message. By extracting them, the old
consumers keep working exactly as before and the new one shares the same table.
This is what the PRD's instruction to "reuse existing infrastructure, do NOT
rebuild" means in practice.

**Where each piece landed** (the usual layers, no exceptions):

| Layer | What was added |
|---|---|
| `Domain` | **nothing** — no new entity, no schema change |
| `Application` | `LinkPreviewMapper`, `YtDlpErrorClassifier` (pure), `ILinkPreviewFetcher`, `LinkPreviewService`, `LinkPreviewDto` |
| `Infrastructure` | `LinkPreviewFetcher`, `CachedLinkPreviewFetcher`, `OpenGraphReader` |
| `API` | one endpoint in `LinksController` |
| Frontend | `ItemHeaderBar`, `LinkPreviewPanel`, `useLinkPreview`, `linkPreviewService` |

**`Domain` being empty in that table is the sign that the decision not to
persist was coherent:** a whole feature without touching the data model.

**Cancellation crosses all four layers**, chained: the hook's `AbortController`
→ the action's `CancellationToken` → the use case's `CreateLinkedTokenSource`
(which adds the 15 s timeout) → `Kill(entireProcessTree)` on the yt-dlp process.
Each layer adds its own reason to stop without knowing about the others.

---

## Summary for studying

- **Global architecture type:** modular monolith (one backend) + a decoupled SPA. **Not** microservices, and that is the right call for a local-first single-user app.
- **Backend:** Clean Architecture in 4 layers with dependencies pointing to the core and dependency inversion (interfaces inside, implementations outside).
- **Frontend:** feature-folder architecture, with the same idea of separating responsibilities into small layers (Page → hook → service → apiClient).
- **Communication:** HTTP/JSON with DTOs, stateless JWT authentication (the token on every request via an interceptor), CORS to allow the frontend's origin.
- **The thread running through the whole design:** every piece has **one single responsibility** and depends on **abstractions**, not details. That makes the system understandable, testable and easy to change piece by piece.
- **And what v1.10 added to the lesson:** the couplings that hurt are the ones **by name** (schema, config, JSON, claims), because no compiler watches them.
- **And what v1.11 added:** when a new feature needs something that already exists buried as a private method, **extract it, do not copy it** — and a decorator lets you add a whole capability (caching) without touching the class that does the work.
