# 📚 CONCEPTS — Guide to the project's concepts, patterns and technologies

> 🇪🇸 Versión en español: [CONCEPTOS.md](CONCEPTOS.md)

Each section explains: **what** the concept is, **where it was applied** (a concrete file), **why it was chosen** and **how to use it**. The cited files also carry an educational comment at the exact spot where the concept is applied.

> 🔤 **v1.10 note.** The code is in **English**; the educational comments and the interface remain in **Spanish**. This document's examples use the current names. The history sections (§10–14 of [ARCHITECTURE](ARQUITECTURA.en.md), What's new v1.1–v1.9 in the [GUIA-TECNICA](GUIA-TECNICA.en.md)) keep the names of their time on purpose.

---

## Index

**Architecture and patterns (backend)**
1. [Clean Architecture](#1-clean-architecture)
2. [SOLID principles](#2-solid-principles)
3. [Dependency injection (DI)](#3-dependency-injection)
4. [Repository pattern](#4-repository-pattern)
5. [Generics](#5-generics)
6. [Unit of Work pattern](#6-unit-of-work-pattern)
7. [DTOs and manual mapping](#7-dtos-and-manual-mapping-without-automapper)
8. [FluentValidation](#8-fluentvalidation)
9. [Middleware and global exception handling](#9-middleware-and-global-exception-handling)
10. [async/await](#10-asyncawait)
11. [Options Pattern](#11-options-pattern)
12. [Interfaces as contracts / ports](#12-interfaces-as-contracts)

**Persistence and security (backend)**
13. [EF Core Code First + migrations + SQLite](#13-ef-core-code-first--migrations--sqlite)
14. [JWT (JSON Web Tokens)](#14-jwt-json-web-tokens)
15. [Password hashing (PBKDF2)](#15-password-hashing-pbkdf2)
16. [Swagger / OpenAPI](#16-swagger--openapi)
17. [CORS](#17-cors)
18. [Streaming with Range Requests](#18-streaming-with-range-requests)
19. [Microsoft.VisualBasic — the Windows Recycle Bin](#19-microsoftvisualbasic--the-windows-recycle-bin)

**Frontend (React)**
20. [Feature-folder architecture](#20-feature-folder-architecture)
21. [Function components and hooks](#21-function-components-and-hooks)
22. [Custom hooks](#22-custom-hooks)
23. [Context API (and why not Zustand)](#23-context-api-and-why-not-zustand)
24. [axios and interceptors](#24-axios-and-interceptors)
25. [react-router-dom and protected routes](#25-react-router-dom-and-protected-routes)
26. [TypeScript as the frontend's contract](#26-typescript-as-the-frontends-contract)
27. [Mantine — the UI component library](#27-mantine--the-ui-component-library)

**🆕 Added in v1.1 (description, search and link→video features)**
28. [Many-to-many in EF Core (tags)](#28-many-to-many-in-ef-core-tags)
29. [Unicode normalization and shadow columns (accent-insensitive search)](#29-unicode-normalization-and-shadow-columns)
30. [Web Speech API (voice dictation)](#30-web-speech-api-voice-dictation)
31. [Debounce, multipart/form-data and object URLs](#31-debounce-multipartform-data-and-object-urls)

**🆕 Added in v1.2 (duplicates and direct download features)**
32. [URL normalization, the UNIQUE constraint and data backfill](#32-url-normalization-the-unique-constraint-and-data-backfill)
33. [External processes: yt-dlp from .NET](#33-external-processes-yt-dlp-from-net)
34. [Stateful singleton and polling (background downloads)](#34-stateful-singleton-and-polling-background-downloads)

**🆕 Added in v1.3 (publication date)**
35. [Metadata extraction, linked tokens and a throttled batch](#35-metadata-extraction-linked-tokens-and-a-throttled-batch)

**🆕 Added in v1.4 (recursive inbox and app-owned trash)**
36. [Recursive traversal, tree cleanup and the app's trash](#36-recursive-traversal-tree-cleanup-and-the-apps-trash)

**🆕 Added in v1.5 (workspaces)**
37. [Dynamic per-request connection, and application vs. business state](#37-dynamic-per-request-connection-and-application-vs-business-state)

**🆕 Added in v1.6 (performance fix)**
38. [Re-renders in React: React.memo and a render window](#38-re-renders-in-react-reactmemo-and-a-render-window)

**🆕 Added in v1.7 (self-lock fix)**
39. [Handles and FileShare on Windows: moving a file that is being read](#39-handles-and-fileshare-on-windows-moving-a-file-that-is-being-read)

**🆕 Added in v1.8 (category icons and quick classify)**
40. [UI preferences in localStorage and derived state with useMemo](#40-ui-preferences-in-localstorage-and-derived-state-with-usememo)

**🔤 Added in v1.10 (ES → EN rename)**
41. [Renaming a live system: data migrations and language as a layer](#41-renaming-a-live-system-data-migrations-and-language-as-a-layer) 🆕

---

## 1. Clean Architecture

**What it is.** Organizing the backend into concentric layers where dependencies always point inwards: `API → Infrastructure → Application → Domain`. The core (Domain) knows no frameworks; the details (DB, disk, JWT) live at the edge.

**Where.** The 4 projects in `backend/`:
- [MediaOrganizer.Domain](backend/MediaOrganizer.Domain/MediaOrganizer.Domain.csproj) — entities, enums, interfaces. Zero external packages.
- [MediaOrganizer.Application](backend/MediaOrganizer.Application/MediaOrganizer.Application.csproj) — services (use cases), DTOs, validators.
- [MediaOrganizer.Infrastructure](backend/MediaOrganizer.Infrastructure/MediaOrganizer.Infrastructure.csproj) — EF Core, disk, JWT, hashing.
- [MediaOrganizer.API](backend/MediaOrganizer.API/MediaOrganizer.API.csproj) — controllers, middleware, startup.

**Why.** You can swap SQLite for another DB, or JWT for another scheme, touching only Infrastructure. The business logic (e.g. "never overwrite when moving") is testable without starting a server or a DB.

**How to use it.** Mental rule: *does this code talk about "organizing media"? → Domain/Application. Does it talk about SQL, HTTP, disk or tokens? → Infrastructure/API.* If an EF Core `using` shows up in Application, something is wrong.

---

## 2. SOLID principles

**What they are.** Five object-oriented design principles.

| Letter | Principle | Where you see it in this project |
|---|---|---|
| **S** — Single responsibility | One reason to change per class | [FileSystemService.cs](backend/MediaOrganizer.Infrastructure/Services/FileSystemService.cs) only touches the disk; [AuthController.cs](backend/MediaOrganizer.API/Controllers/AuthController.cs) only translates HTTP; validation lives apart in [Validators/](backend/MediaOrganizer.Application/Validators/AuthValidators.cs) |
| **O** — Open/Closed | Extend without modifying | [Repository.cs](backend/MediaOrganizer.Infrastructure/Persistence/Repositories/Repository.cs): the concrete repos *inherit* the CRUD and *add* queries, without touching the base class |
| **L** — Liskov substitution | A derived type works where the base is expected | Any concrete `IRepository<T>` (MediaItemRepository, CategoryRepository…) is interchangeable wherever the interface is asked for |
| **I** — Interface segregation | Small, specific contracts | [IMediaItemRepository.cs](backend/MediaOrganizer.Domain/Interfaces/IMediaItemRepository.cs) exposes only the queries the domain needs, not a giant `IQueryable` |
| **D** — Dependency inversion | Depend on abstractions | [MediaItemService.cs](backend/MediaOrganizer.Application/Services/MediaItemService.cs) uses `IFileSystemService` and `IUnitOfWork`; never `new FileSystemService()` nor `new AppDbContext()` |

**Why.** They are the basis for keeping the code maintainable and testable as it grows.

---

## 3. Dependency injection

**What it is.** Classes *declare* what they need in their constructor and a container (.NET's built-in one) constructs them, resolving the whole graph. Nobody `new`s their dependencies.

**Where.**
- Registration: [Application/DependencyInjection.cs](backend/MediaOrganizer.Application/DependencyInjection.cs), [Infrastructure/DependencyInjection.cs](backend/MediaOrganizer.Infrastructure/DependencyInjection.cs), assembled in [Program.cs](backend/MediaOrganizer.API/Program.cs).
- Consumption: any service or controller, e.g. [AuthService.cs](backend/MediaOrganizer.Application/Services/AuthService.cs).

**Why.** It decouples (services know interfaces, not classes), allows tests with doubles, and centralizes the **lifetimes**:
- `Scoped` (one instance per request): services and the `DbContext` — so the whole request shares a transaction.
- `Singleton` (one for the whole app): stateless services like the hasher or the JWT generator.

**How to use it.** A new dependency = (1) define the interface in Application/Domain, (2) implement it in Infrastructure, (3) register it in that layer's `DependencyInjection.cs`, (4) ask for it in the constructor.

---

## 4. Repository pattern

**What it is.** Putting an interface between the business logic and data access: services ask for "give me the pending links" without knowing EF Core and SQL are behind it.

**Where.** Contracts in [Domain/Interfaces/](backend/MediaOrganizer.Domain/Interfaces/IRepository.cs); implementations in [Infrastructure/Persistence/Repositories/](backend/MediaOrganizer.Infrastructure/Persistence/Repositories/MediaItemRepository.cs).

**Why.** (1) The queries live in one place with an expressive name (`SearchClassifiedAsync`), not repeated across services. (2) The Application layer stays testable without a real DB.

**How to use it.** A new query? Add it to the specific interface (e.g. `IMediaItemRepository`) and to its implementation. Avoid exposing `IQueryable` — the repository should return results, not half-built queries.

---

## 5. Generics

**What they are.** Type parameters (`<T>`) that let you write code once and use it with many types, with compile-time safety.

**Where.**
- [IRepository&lt;T&gt;](backend/MediaOrganizer.Domain/Interfaces/IRepository.cs): the generic CRUD contract, with the `where T : class` constraint.
- [Repository&lt;T&gt;](backend/MediaOrganizer.Infrastructure/Persistence/Repositories/Repository.cs): a single CRUD implementation for the 4 entities (EF's `Context.Set<T>()` is generic too).
- On the frontend, TypeScript generics: `apiClient.get<MediaItem[]>(...)`, `useState<Category[]>([])`.

**Why.** Without generics we would have 4 nearly identical repo classes (duplication) or one based on `object` (untyped). With `<T>` the compiler guarantees that a category repo's `GetByIdAsync` returns `Category`, not "something".

---

## 6. Unit of Work pattern

**What it is.** An object that groups the repositories and offers a single `SaveChangesAsync()`: all the changes of an operation are committed together (one transaction) or not at all.

**Where.** [IUnitOfWork.cs](backend/MediaOrganizer.Domain/Interfaces/IUnitOfWork.cs) and [UnitOfWork.cs](backend/MediaOrganizer.Infrastructure/Persistence/UnitOfWork.cs).

**Why.** Renaming a category updates the category **and** the paths of all its items: it must be atomic. It also simplifies DI: services receive one `IUnitOfWork` instead of 4 repositories.

**How to use it.** In the services: you mutate entities via `_uow.Items` / `_uow.Categories` and at the end **a single** `await _uow.SaveChangesAsync()`. The repositories never save on their own.

---

## 7. DTOs and manual mapping (without AutoMapper)

**What it is.** A DTO (Data Transfer Object) is the object that travels over HTTP, separate from the DB entity. Mapping converts entity ↔ DTO.

**Where.** DTOs in [Application/DTOs/](backend/MediaOrganizer.Application/DTOs/Items/ItemDtos.cs) (as C# `record`s: immutable, value equality). Mapping in [MappingExtensions.cs](backend/MediaOrganizer.Application/Mapping/MappingExtensions.cs) with **extension methods** (`item.ToDto()`).

**Why DTOs.** Never expose entities: `User` contains `PasswordHash`; `MediaItemDto` adds computed fields (`previewable`, `extension`) that the entity does not have.

**Why manual mapping and not AutoMapper (a consulted decision).** For ~2 mappings, AutoMapper adds "magic" reflection: errors show up at runtime and code navigation breaks. With manual extensions the compiler warns if a field is missing and the mapping reads line by line — ideal for an educational project. AutoMapper pays for itself when there are dozens of mappings with uniform conventions.

**How to use it.** A new field in the response → add it to the DTO `record` and to `ToDto()`; the compiler forces you to complete everything.

---

## 8. FluentValidation

**What it is.** A declarative validation library: each DTO has a class of chainable rules (`RuleFor(x => x.Email).NotEmpty().EmailAddress()`).

**Where.** [Application/Validators/](backend/MediaOrganizer.Application/Validators/AuthValidators.cs) (auth, categories, items, links, settings). Bulk registration with `AddValidatorsFromAssembly` in [Application/DependencyInjection.cs](backend/MediaOrganizer.Application/DependencyInjection.cs); auto-validation enabled with `AddFluentValidationAutoValidation()` in [Program.cs](backend/MediaOrganizer.API/Program.cs).

**Why.** It takes validation out of the controllers (SRP), allows readable complex rules (e.g. in [ItemValidators.cs](backend/MediaOrganizer.Application/Validators/ItemValidators.cs): stars are optional but 1–5 *if present*, with `.When()`), and with auto-validation an invalid request answers **400** before touching your code.

**How to use it.** A new DTO → an `AbstractValidator<MyDto>` class in Validators/. It registers itself (the assembly scan finds it).

---

## 9. Middleware and global exception handling

**What it is.** The ASP.NET Core pipeline is a chain of "links" (middleware) that every request goes through. Your own can wrap all the others in a try/catch.

**Where.** [ExceptionHandlingMiddleware.cs](backend/MediaOrganizer.API/Middleware/ExceptionHandlingMiddleware.cs), registered **first** in [Program.cs](backend/MediaOrganizer.API/Program.cs) (pipeline order matters: exceptions → swagger → CORS → authentication → authorization → controllers).

**Why.** Services throw semantic exceptions ([NotFoundException](backend/MediaOrganizer.Application/Common/Exceptions/NotFoundException.cs) → 404, [ConflictException](backend/MediaOrganizer.Application/Common/Exceptions/ConflictException.cs) → 409) without knowing about HTTP; the translation happens in a single place. Unforeseen errors → 500 with a generic message (never stack traces to the client) and a full log on the server.

**How to use it.** A violated business rule → `throw new ConflictException("a clear message for the user")` in the service. Do not write try/catch in controllers.

---

## 10. async/await

**What it is.** C#'s asynchronous model: `await` suspends the method while it waits for I/O (DB, disk) and **releases the thread** to serve other requests; when the wait ends, the method continues.

**Where.** The whole chain: controllers → services ([AuthService.cs](backend/MediaOrganizer.Application/Services/AuthService.cs) has the explanatory comment) → repositories (`ToListAsync`, `SaveChangesAsync`). On the frontend, `async/await` over axios promises ([useInbox.ts](frontend/src/features/inbox/useInbox.ts)).

**Why.** A server with few threads can serve many connections if it does not block them waiting for the DB. In the browser, it is the natural way to consume HTTP.

**How to use it.** Asynchrony is "contagious" upwards: if you call something `async`, your method is too and returns `Task<T>`. Never use `.Result` or `.Wait()` (blocking).

---

## 11. Options Pattern

**What it is.** Binding a section of `appsettings.json` to a typed class and injecting it with `IOptions<T>`.

**Where.** [JwtSettings.cs](backend/MediaOrganizer.Application/Common/JwtSettings.cs) ← the `"Jwt"` section of [appsettings.json](backend/MediaOrganizer.API/appsettings.json), bound in Program.cs and consumed in [JwtTokenGenerator.cs](backend/MediaOrganizer.Infrastructure/Services/JwtTokenGenerator.cs).

**Why.** It avoids magic strings (`Configuration["Jwt:Key"]`) scattered through the code; the token's parameters live in a class with names and types.

> ⚠️ **The trap this hides (found in v1.10, see §41):** the binding works **by property name**. If you rename a property in the Options class and do not migrate the JSON key, the binding **silently** falls back to the default. That is exactly what had happened with `Jwt:ExpiracionHoras` → `ExpirationHours`.

---

## 12. Interfaces as contracts

**What it is.** Besides the repositories, every "outside world" operation has its interface (port) in Application and its implementation (adapter) in Infrastructure.

**Where.** [IFileSystemService](backend/MediaOrganizer.Application/Interfaces/IFileSystemService.cs) (disk), [IJwtTokenGenerator](backend/MediaOrganizer.Application/Interfaces/IJwtTokenGenerator.cs), [IPasswordHasher](backend/MediaOrganizer.Application/Interfaces/IPasswordHasher.cs).

**Why.** [MediaItemService](backend/MediaOrganizer.Application/Services/MediaItemService.cs) implements the PRD's most delicate rule (move first, write the DB after, revert if it fails) against the disk's **interface**: that logic can be tested with a fake in-memory disk.

---

## 13. EF Core Code First + migrations + SQLite

**What it is.** EF Core is .NET's ORM: it maps C# classes to tables. *Code First* = the model is born in the code and the **migrations** generate/update the SQL schema. SQLite is a database embedded in a single file.

**Where.**
- [AppDbContext.cs](backend/MediaOrganizer.Infrastructure/Persistence/AppDbContext.cs): DbSets + Fluent API (unique indexes, enums stored as text, FKs with `DeleteBehavior.Restrict` protecting the "do not delete categories with content" rule).
- [Migrations/](backend/MediaOrganizer.Infrastructure/Migrations/): the `InitialCreate` migration generated with `dotnet ef`.
- Automatic application on startup: `db.Database.Migrate()` in [Program.cs](backend/MediaOrganizer.API/Program.cs).
- LINQ→SQL queries in [MediaItemRepository.cs](backend/MediaOrganizer.Infrastructure/Persistence/Repositories/MediaItemRepository.cs) (note the **composable query** pattern: filter `Where`s are added conditionally and EF builds a single SQL; and `AsNoTracking()` on reads for performance).

**Why SQLite.** A PRD requirement: local-first, zero installation, backup = copying `organizador.db`.

**How to use it.** You change an entity → `dotnet ef migrations add MyChange --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API` → restart the API (it applies the migration itself). Model configuration: always in `OnModelCreating` (Fluent API), not with attributes, to keep Domain clean.

> ⚠️ **Two traps that v1.10 uncovered (§41):** (1) a table takes its name from the **`DbSet`**, not from the type — `MediaItem`'s table is `Items`; (2) with a rename, the scaffolding generates `DropTable`+`CreateTable` and **deletes the data**.

---

## 14. JWT (JSON Web Tokens)

**What it is.** A signed three-part token (`header.payload.signature`). The payload carries *claims* (id, email); the HMAC-SHA256 signature with the server's key makes it unforgeable. **Stateless** authentication: the server stores no sessions.

**Where.**
- Issuing: [JwtTokenGenerator.cs](backend/MediaOrganizer.Infrastructure/Services/JwtTokenGenerator.cs) (`sub`, `email`, `jti` claims, 8 h expiry).
- Validation: the `AddJwtBearer` configuration in [Program.cs](backend/MediaOrganizer.API/Program.cs) (issuer, audience, lifetime, signature).
- Protection: `[Authorize]` at class level on every controller except [AuthController](backend/MediaOrganizer.API/Controllers/AuthController.cs) (`[AllowAnonymous]`).
- A special case: `/api/media` accepts the token via query string (`?access_token=`) because `<video>/<img>` tags cannot send headers — the same mechanism SignalR uses (the `OnMessageReceived` event).

**Why.** An explicit request in the specification (the original PRD excluded it; it was decided to include it for educational purposes). It is the de facto standard for APIs.

**How to use it.** Login → you store the `token` → you send it in `Authorization: Bearer <token>`. In Swagger, the **Authorize** button. The signing key lives in appsettings.json — in real production it would go in an environment secret, never in the repo.

> Since v1.5 the token also carries a **`workspace`** claim (renamed from `espacio` in v1.10): a token from one workspace is rejected in another (§37).

---

## 15. Password hashing (PBKDF2)

**What it is.** Storing an irreversible *hash* of the password, never the password. PBKDF2 applies 100,000 iterations of SHA-256 with a random **salt** per user.

**Where.** [Pbkdf2PasswordHasher.cs](backend/MediaOrganizer.Infrastructure/Services/Pbkdf2PasswordHasher.cs) — it uses only native .NET APIs (`Rfc2898DeriveBytes`), no external libraries. Stored format: `iterations.salt.hash`.

**Why.** The unique salt defeats rainbow tables; the iterations make brute force expensive; comparing with `CryptographicOperations.FixedTimeEquals` avoids *timing attacks*. An extra detail in [AuthService.cs](backend/MediaOrganizer.Application/Services/AuthService.cs): login fails with the same generic message whether or not the email exists (anti user-enumeration).

> **A v1.10 detail worth noting (§41.4):** what is stored is the **value** `100000`, not the name of the `Iterations` constant. That is why renaming the constant does **not** invalidate existing passwords. Knowing what gets stored — a value or a name — is the difference between a safe rename and a data migration.

---

## 16. Swagger / OpenAPI

**What it is.** Interactive API documentation generated automatically from the controllers (the **Swashbuckle** library).

**Where.** Configured in [Program.cs](backend/MediaOrganizer.API/Program.cs) with `AddSecurityDefinition("Bearer", ...)`: that adds the **Authorize** button to test protected endpoints with your JWT. UI at http://localhost:5058/swagger.

**Why.** To test the API without writing a single curl, and to see the full contract (routes, DTOs, response codes) always up to date.

---

## 17. CORS

**What it is.** A browser mechanism that blocks calls between different origins unless the server explicitly allows them.

**Where.** The `"Frontend"` policy in [Program.cs](backend/MediaOrganizer.API/Program.cs), the allowed origin configurable in [appsettings.json](backend/MediaOrganizer.API/appsettings.json) (`http://localhost:5173`).

**Why.** In development the frontend (5173) and the API (5058) are different origins; without CORS the browser would reject every call.

---

## 18. Streaming with Range Requests

**What it is.** HTTP allows requesting *fragments* of a file (`Range: bytes=1000-2000`). That is what makes it possible to jump to the middle of a video without downloading it whole.

**Where.** [MediaController.cs](backend/MediaOrganizer.API/Controllers/MediaController.cs): `File(stream, contentType, enableRangeProcessing: true)` — ASP.NET Core resolves the ranges, ETags and streaming from disk without loading the file into RAM. The frontend's player is HTML5's native `<video controls>` ([MediaPreview.tsx](frontend/src/components/MediaPreview.tsx)).

> Since v1.7 the stream is opened by hand instead of using `PhysicalFile`, to share the rename permission — see §39.

---

## 19. Microsoft.VisualBasic — the Windows Recycle Bin

**What it is.** `Microsoft.VisualBasic.FileIO.FileSystem` is an **official .NET API** (inherited from the Visual Basic world, but perfectly usable from C#) that exposes Windows shell operations, among them *send to the Recycle Bin*.

**Where.** [FileSystemService.SendToRecycleBin](backend/MediaOrganizer.Infrastructure/Services/FileSystemService.cs): `FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin)`. It requires `<TargetFramework>net8.0-windows</TargetFramework>` + `<UseWindowsForms>true</UseWindowsForms>` in [Infrastructure's csproj](backend/MediaOrganizer.Infrastructure/MediaOrganizer.Infrastructure.csproj) (the assembly lives in the Windows desktop framework).

**Why it was chosen (a consulted decision).** The PRD requires that deleting is **never** permanent (RF-13 and section 9): `File.Delete` deletes forever. The alternatives were a manual P/Invoke to `SHFileOperation` (fragile interop code to hand-write) or this official managed API. The official API won: one line, maintained by Microsoft. The cost is tying the backend to Windows — acceptable because the PRD defines the app as local to one Windows PC.

**How to use it.** `RecycleOption.SendToRecycleBin` is the key; with `DeletePermanently` it would be a normal delete. `UIOption.OnlyErrorDialogs` avoids Windows' confirmation dialog (our UI already asks for confirmation).

> Since v1.4, deleting an item no longer uses this: it moves the file to the app's own "Para eliminar" folder. This API is kept for the "Vaciar" button (§36).

---

## 20. Feature-folder architecture

**What it is.** The frontend is organized by **functionality**, not by file type: `features/inbox/` contains the inbox's page, hook, service and types — all together.

**Where.** [frontend/src/features/](frontend/src/features/): `auth/`, `settings/`, `categories/`, `inbox/`, `links/`, `library/`. Cross-cutting code lives outside: [components/](frontend/src/components/StarRating.tsx) (shared UI), [lib/](frontend/src/lib/apiClient.ts) (API), [types.ts](frontend/src/types.ts) (shared models).

**Why.** To work on "links" you open a single folder; deleting a feature means deleting its folder. The alternative (global `components/`, `hooks/`, `services/` folders) scatters each piece of functionality across the whole tree.

**How to use it.** A new feature = a new folder in `features/` with its `*Page.tsx`, `*Service.ts`, `use*.ts`. Only what 2+ features use is "promoted" to `components/`/`lib/` (that is how StarRating and MediaPreview got there).

---

## 21. Function components and hooks

**What it is.** Components are functions returning JSX; *hooks* (`useState`, `useEffect`, `useMemo`, `useCallback`) give them state and a lifecycle.

**Where (representative examples).**
- `useState` + a controlled form: [LoginPage.tsx](frontend/src/features/auth/LoginPage.tsx) — React state is the single source of truth for the inputs.
- `useEffect` to load data on mount: [useCategories.ts](frontend/src/features/categories/useCategories.ts).
- `useMemo` (derived values) and `useCallback` (stable function identity): [useInbox.ts](frontend/src/features/inbox/useInbox.ts), [AuthContext.tsx](frontend/src/features/auth/AuthContext.tsx).
- A reusable controlled component (no state of its own, everything via props): [StarRating.tsx](frontend/src/components/StarRating.tsx).
- The `key` trick to remount a component: in [InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx), `<MediaPreview key={current.id}>` resets the player when the item changes.

**Why.** It is React's standard model since 2019; classes are obsolete in practice.

---

## 22. Custom hooks

**What it is.** `useSomething()` functions that package hook logic to reuse it and to separate *logic* from *rendering*.

**Where.**
- [useInbox.ts](frontend/src/features/inbox/useInbox.ts): the whole review-queue mechanic (current item, advance, skip, remove). `InboxPage` is left with almost only JSX.
- [useCategories.ts](frontend/src/features/categories/useCategories.ts): loading + reloading categories, used by 4 different pages (DRY).
- [useLibrary.ts](frontend/src/features/library/useLibrary.ts): filters that re-query the API when they change (the `useEffect`-with-dependencies pattern).
- [useAuth](frontend/src/features/auth/AuthContext.tsx): access to the session context with validation.

**How to use them.** If two components repeat the same `useState`+`useEffect`, extract a hook. Rule: hooks are only called at the top level of components or other hooks.

---

## 23. Context API (and why not Zustand)

**What it is.** React's native mechanism for sharing state with a whole subtree without passing props level by level.

**Where.** [AuthContext.tsx](frontend/src/features/auth/AuthContext.tsx): `AuthProvider` wraps the app in [main.tsx](frontend/src/main.tsx) and exposes `{ email, isAuthenticated, login, register, logout }` via `useAuth()`. The initial session is restored from `localStorage` (the JWT is self-contained).

**Why Context and not Zustand (a justified decision).** The only real global state in this app is the session: it changes very rarely (login/logout), so Context's weak point (re-renders when the value changes) is irrelevant. Everything else (inbox, filters, categories) is *its feature's* state, handled with local custom hooks. Zustand pays off when there is a lot of shared state between distant features that changes frequently — here it would only add a dependency and one more concept to learn. **The rule applied: the simplest tool that meets the requirement.**

---

## 24. axios and interceptors

**What it is.** axios is the HTTP client; **interceptors** are functions that run automatically before every request or after every response.

**Where.** [lib/apiClient.ts](frontend/src/lib/apiClient.ts) — the centralized API service:
- A single instance with a `baseURL` (nobody writes full URLs).
- A **request** interceptor: attaches `Authorization: Bearer <token>` from localStorage to *every* call — no component knows about tokens.
- A **response** interceptor: a 401 (expired token) clears the session and redirects to /login, in one place.
- The `mediaUrl(id)` helper: a streaming URL with the token in the query (media tags do not send headers).
- The `errorMessage` helper: extracts the `{ error }` our exception middleware emits — the circle closes: backend and frontend share the error format.

**Why.** Cross-cutting concerns: authentication and expired-session handling solved once for the app's ~15 calls.

---

## 25. react-router-dom and protected routes

**What it is.** The standard routing library for React SPAs: URLs ↔ components without reloading the page.

**Why it was chosen (a consulted decision).** The spec asks for "protected routes" and navigation between 5 pages; implementing a router by hand is reinventing a complex wheel (history API, nesting, params). react-router-dom is the de facto standard with years of maintenance.

**Where and how it is used.**
- Route definitions: [App.tsx](frontend/src/App.tsx) — `<Routes>/<Route>`, with **nested** routes.
- Protected routes: [ProtectedRoute.tsx](frontend/src/features/auth/ProtectedRoute.tsx) — if there is no session, `<Navigate to="/login">`; if there is, `<Outlet/>` renders the children. It is declared **once** and protects all 5 pages. (Real security comes from the backend with `[Authorize]`; this is user experience.)
- Shared layout: [Layout.tsx](frontend/src/components/Layout.tsx) — the navigation bar renders once and `<Outlet/>` inserts the active page; `<NavLink>` marks only the active link.
- Programmatic navigation: `useNavigate()` after login ([LoginPage.tsx](frontend/src/features/auth/LoginPage.tsx)).

---

## 26. TypeScript as the frontend's contract

**What it is.** Static types over JavaScript. The types in [types.ts](frontend/src/types.ts) (`MediaItem`, `Category`) are the **mirror of the backend's DTOs**.

**Where.** The whole frontend is `.ts/.tsx`. Services type their responses (`apiClient.get<MediaItem[]>`), components type their props (interfaces in [StarRating.tsx](frontend/src/components/StarRating.tsx)), and *union types* (`type: 'video' | 'image' | 'link' | 'file'`) turn a forgotten `switch` into a compile error.

**Why.** If the backend changes a DTO, you update `types.ts` and the compiler points at **every** affected component before anything runs.

> ⚠️ **But the mirror is not automatic (§41):** JSON serialization binds **by name**. TypeScript checks that the frontend is coherent with `types.ts`, not that `types.ts` is coherent with the backend. In v1.10 the contract was half-Spanish and nothing complained.

---

## 27. Mantine — the UI component library

**What it is.** Mantine is a library of ready-to-use **React components** (buttons, inputs, selects, cards, modals, notifications, star ratings…) plus a theming system. Unlike Bootstrap (which is mostly CSS with classes), Mantine gives **typed React components** that already bring their behaviour and accessibility.

**Where.**
- Configuration: [main.tsx](frontend/src/main.tsx) wraps the app in `<MantineProvider theme={theme} defaultColorScheme="dark">` (native dark mode, which is why it fits the original design); [theme.ts](frontend/src/theme.ts) centralizes the primary colour, radii and font; [postcss.config.cjs](frontend/postcss.config.cjs) enables the PostCSS preset Mantine requires.
- Used on every screen: [LoginPage.tsx](frontend/src/features/auth/LoginPage.tsx) (`TextInput`, `PasswordInput`, `Paper`, `Alert`), [Layout.tsx](frontend/src/components/Layout.tsx) (`AppShell` with a fixed header), [InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx) (`Grid`, `Card`, `Select`, `Badge`), [LibraryPage.tsx](frontend/src/features/library/LibraryPage.tsx) (filters with `Select`, `ActionIcon`), [LinksPage.tsx](frontend/src/features/links/LinksPage.tsx) (`Textarea`, `FileButton`).
- Mantine's `Rating` component replaced the hand-made stars: [StarRating.tsx](frontend/src/components/StarRating.tsx) is now a thin wrapper that only adapts the `null = unrated` convention.

**Why it was chosen (a consulted decision).** An improvement to the visual look was requested. Against the evaluated alternatives:
- **React-Bootstrap** (the familiar-sounding option): classic components, but a more generic look and dark mode needs more configuration.
- **Material UI**: very complete but heavier and more opinionated.
- **Mantine** (chosen): dark mode out of the box (fits the dark theme we already had), very polished defaults and the specific components this app needs (`Select`, `Rating`, `FileButton`, `Notifications`). The best result/effort ratio for a dashboard-style app.

**How it was applied without breaking the logic.** The change was **presentation only**: all the logic (the `useInbox`/`useLibrary`/`useCategories` custom hooks, services, `AuthContext`, interceptors) was left intact. The JSX markup was replaced and almost all the manual CSS was deleted (`index.css` is now minimal; styling lives in the theme and the components). Encapsulating `StarRating` was key: since the inbox, links and library used it through its props interface, changing its insides to Mantine did not touch any of those pages.

**How to use it.** A new component is built by composing pieces of `@mantine/core` (`import { Button, Card, Stack } from '@mantine/core'`). To change the global look (e.g. a different primary colour), you edit `theme.ts`, not each component.

---

## 28. Many-to-many in EF Core (tags)

*Added in v1.1 for the "Hybrid description format" PRD. Why it changed: an item can have several tags and a tag belongs to several items — the 1:N relation of categories is not enough to model that.*

**What it is.** An N:M relation materializes in SQL with a **join table**: `ItemTags` stores (ItemId, TagId) pairs with a **composite primary key** so the same pair cannot repeat.

**Where.** The [Tag.cs](backend/MediaOrganizer.Domain/Entities/Tag.cs) and [ItemTag.cs](backend/MediaOrganizer.Domain/Entities/ItemTag.cs) entities; configuration with `HasKey(ie => new { ie.ItemId, ie.TagId })` and cascade delete in [AppDbContext.cs](backend/MediaOrganizer.Infrastructure/Persistence/AppDbContext.cs); queries with `Include(...).ThenInclude(...)` (two-level loading: item → join → tag) and `Any()` filters that EF translates to `EXISTS` in [MediaItemRepository.cs](backend/MediaOrganizer.Infrastructure/Persistence/Repositories/MediaItemRepository.cs).

**Why an explicit join entity** (EF also supports implicit N:M): seeing the table "face on" makes the model clearer to study, and leaves room to add columns later. The text→tags synchronization (the text is the source of truth, RF-F06) lives in [TagService.cs](backend/MediaOrganizer.Application/Services/TagService.cs): it compares the text's hashtags with the existing associations and adds/removes only the difference.

---

## 29. Unicode normalization and shadow columns

*Added in v1.1 for the search PRD (RF-B02: searching "saltenas" must find "salteñas"). Why it changed: SQLite cannot strip accents in SQL, so the comparison could not be done in the query.*

**What it is.** **Unicode NFD decomposition** separates each accented letter into a base letter + a diacritic mark ("ñ" → "n" + "~"); discarding the marks leaves "flat" text. Since SQLite cannot do it in SQL, we store already-normalized **shadow columns** (`NormalizedName`, `NormalizedDescription`) and search over them with `LIKE` — exactly the solution the PRD §6 proposes.

**Where.**
- The pure normalizer: [TextNormalizer.cs](backend/MediaOrganizer.Domain/Common/TextNormalizer.cs) (in Domain: dependency-free logic used by several layers).
- The key trick: [AppDbContext.cs](backend/MediaOrganizer.Infrastructure/Persistence/AppDbContext.cs) **overrides `SaveChangesAsync`** and recomputes the shadow columns of every added/modified item. Centralized there, it is *impossible* for a service to forget to update them.
- The same algorithm on the frontend for accent-insensitive highlighting: [HighlightedText.tsx](frontend/src/features/library/HighlightedText.tsx) (it normalizes character by character and marks the indices in the original text).
- Parsing the search syntax (`#tag` vs terms, implicit AND): [LibraryService.cs](backend/MediaOrganizer.Application/Services/LibraryService.cs).

**A future improvement documented in the PRD:** migrating to SQLite FTS5 if the volume grows; since the parsing lives in the backend, that change would be internal (the endpoint would not change).

---

## 30. Web Speech API (voice dictation)

*Added in v1.1. Context: the format and search PRDs depended on a base dictation PRD that was not implemented; it was decided (a consulted scope question) to implement the field + dictation together using the browser's native API.*

**What it is.** A speech recognition API **included in the browser** (`SpeechRecognition`/`webkitSpeechRecognition` in Chrome and Edge): you configure the language (`es-ES`), receive transcriptions via events, and it needs **no library and no API key**.

**Where.** [DescriptionInput.tsx](frontend/src/components/DescriptionInput.tsx): the 🎤 button, accumulation of final results, and the **PRD's post-processing** (RF-F04): the regex `/(hashtag|etiqueta)\s+(word)/` turns the dictated *"...hashtag receta"* into `#receta`. Both trigger words are accepted (a decision on the PRD's open question 1: supporting both costs nothing).

> 🔤 Those two trigger words stay **in Spanish** even after v1.10: they are what the user *pronounces*, not code.

**An honest limitation (also documented in the GUIA-TECNICA):** in Chrome the audio is processed on Google's servers → dictation **requires internet**. It is the only exception to the project's local-first principle; it was accepted because the alternative (a local speech model) would demand enormous dependencies. If there is no support (Firefox), the button is disabled with a notice — *graceful degradation*.

**A bonus from the same component:** the **live hashtag highlighting** (RF-F01) uses the *backdrop* technique: a `div` behind the `textarea` renders the same text with the `#tags` coloured, and the `textarea` on top has transparent text (only its caret is visible). It requires **identical** font and padding in both — which is why they share a style object.

---

## 31. Debounce, multipart/form-data and object URLs

*Added in v1.1: three specific techniques that hold up live search and the link→video conversion.*

**Debounce (RF-B06).** Searching "as you type" without bombarding the API: it waits ~250 ms after the user stops typing before querying. In [LibraryPage.tsx](frontend/src/features/library/LibraryPage.tsx) with `useDebouncedValue` from `@mantine/hooks` (already installed — zero new dependencies): the input updates local state instantly (the UI feels alive) and only the "settled" value fires the request.

**multipart/form-data (RF-L04).** The only HTTP format that allows sending a **binary file together with text fields** in a single request. Frontend: `FormData` in [itemsApi.ts](frontend/src/lib/itemsApi.ts) (axios builds the multipart itself). Backend: `IFormFile` + `[FromForm]` in [ItemsController.cs](backend/MediaOrganizer.API/Controllers/ItemsController.cs), with `[RequestSizeLimit]` raised to 2 GB (ASP.NET's default cap, ~28 MB, is far too small for videos). The controller passes the file to Application **as a `Stream`** — Application does not know `IFormFile`, which is an ASP.NET type: the layers stay clean.

**Object URLs (RF-L03).** `URL.createObjectURL(file)` creates a local URL to a file the user picked **without uploading it**: that makes the attached video's preview instant and, if the user cancels or presses "Quitar video", *nothing was ever transferred or written* — the PRD's edge-case atomicity comes free from the design. The URL is released with `revokeObjectURL` on unmount (avoiding memory leaks). In [InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx) and [LinksPage.tsx](frontend/src/features/links/LinksPage.tsx).

**The server-side atomicity** repeats the main PRD's 8.4 pattern: disk first (writing the file with the shared anti-collision rule in [FileSystemService.cs](backend/MediaOrganizer.Infrastructure/Services/FileSystemService.cs)), the DB after; if the DB fails the just-written copy is deleted ([MediaItemService.ConvertLinkToVideoAsync](backend/MediaOrganizer.Application/Services/MediaItemService.cs)).

---

## 32. URL normalization, the UNIQUE constraint and data backfill

*Added in v1.2 for the "Duplicate links" PRD. Why it changed: the same link arrived with different tracking (`?utm_source=...`), different case or a short form (`youtu.be`), and the system treated them as different.*

**What it is.** Three pieces working together:
1. **Canonical normalization** ([UrlNormalizer.cs](backend/MediaOrganizer.Domain/Common/UrlNormalizer.cs)): converts each URL into a unique form — lowercase, no `www./m.`, no trailing slash, no tracking parameters (content ones like `?v=` are kept), `youtu.be/X` → `youtube.com/watch?v=X`, and the remaining parameters sorted alphabetically (so `?a=1&b=2` = `?b=2&a=1`). It uses .NET's `Uri` class to break the URL into parts instead of manipulating strings by hand.
2. **The UNIQUE constraint in the DB** (RF-DUP04, [AppDbContext.cs](backend/MediaOrganizer.Infrastructure/Persistence/AppDbContext.cs)): the `NormalizedUrl` column has a unique index — the "safety net": even if all the logic failed, a duplicate INSERT is rejected by SQLite. A SQLite detail: a UNIQUE index allows multiple NULLs, so files (which have no URL) do not clash with each other.
3. **Migration backfill** ([LinkService.BackfillNormalizedUrlsAsync](backend/MediaOrganizer.Application/Services/LinkService.cs), invoked on startup in [Program.cs](backend/MediaOrganizer.API/Program.cs)): links created BEFORE the feature do not have the field; on the first startup it is computed for all of them. **The interesting case:** if two legacy links are duplicates of each other, only the oldest can receive the value (the unique index does not allow two); the rest stay NULL and are resolved with the "Eliminar duplicados" button, which detects groups by computing the normalization **on the fly** (it does not trust the column alone). It is idempotent: on later startups there is nothing pending and it does nothing.

**A noted design decision:** unlike the search shadow columns (§29, maintained automatically in `SaveChangesAsync`), `NormalizedUrl` is assigned **explicitly** only when the link is created. The reason: if the override always recomputed it, any update (e.g. changing stars) on a legacy duplicate with a NULL field would try to assign it an already-taken value and blow up the UNIQUE constraint in an operation that has nothing to do with it. Lesson: automatic derived data is convenient, but when it carries a uniqueness constraint it is better to control it by hand.

**Where else.** The deduplication on input (batch + system, with a breakdown for the summary) is in [LinkService.AddLinksAsync](backend/MediaOrganizer.Application/Services/LinkService.cs); the cleanup with partial data transfer (RF-DUP07) is in `RemoveDuplicatesAsync` in the same file.

---

## 33. External processes: yt-dlp from .NET

*Added in v1.2 for the "Direct download" PRD. Why: downloading video from hundreds of platforms is a huge problem already solved by yt-dlp (open source, de facto standard); reimplementing it would be absurd.*

**What it is.** `System.Diagnostics.Process` lets you launch **another program** from .NET, pass it arguments and read its output. [YtDlpDownloader.cs](backend/MediaOrganizer.Infrastructure/Services/YtDlpDownloader.cs) launches `yt-dlp.exe` and:
- reads its **stdout live** (the `OutputDataReceived` event) parsing the progress with a regex over `[download]  43.2% ...` lines (the `--newline` flag is key: without it, yt-dlp overwrites the same line and there is nothing to parse);
- accumulates its **stderr** and, when it ends, classifies it into error types ([the PRD 6.2 table](docs/prd/PRD-feature-descarga-directa.md)): "Unsupported URL" → *not a video*, "Private video" → *private/deleted*, "DRM" → *not allowed*, etc. Each type has its user message in plain language;
- is **cancelled** by killing the process tree (`process.Kill(entireProcessTree: true)`) registered on the `CancellationToken` — so the frontend's Cancel button ends the real yt-dlp.

**The clean contract:** Application defines [IVideoDownloader](backend/MediaOrganizer.Application/Interfaces/IVideoDownloader.cs) — note that it **does not throw exceptions for download failures**: it returns a typed `DownloadResult`, because the PRD treats failure as a *first-class state* (some platforms simply do not allow downloading). Infrastructure implements it; if the engine changes tomorrow, the contract stays.

**Where the executables live (a consulted decision):** in `tools/` **inside the project**, not installed in the system — reversible, self-contained and without touching the PATH. The app checks they are present on startup and exposes `GET /api/downloads/engine` so the UI can disable the button with the reason if they are missing.

---

## 34. Stateful singleton and polling (background downloads)

*Added in v1.2. Why: a download takes minutes; it cannot live inside an HTTP request (timeout, no visible progress).*

**What it is.** The **start + polling** pattern: `POST /api/downloads` starts the task and answers instantly (**202 Accepted**); the frontend queries `GET /api/downloads/current` every 600 ms to paint the progress; `POST /api/downloads/cancel` aborts it.

**Where.** [DownloadService.cs](backend/MediaOrganizer.Application/Services/DownloadService.cs), registered as a **singleton** on purpose — the PRD fixes "one download at a time" (4.5), so ONE instance for the whole app holds the state (`downloading → saving → success | error`), protected with a `lock` because several threads touch it. The frontend consumes it all with the [useVideoDownload.ts](frontend/src/lib/useVideoDownload.ts) hook, shared by inbox and links (the same DRY rule as `useCategories`): the polling interval **only exists while a download is active**.

**Two techniques inside worth studying:**
- **Singleton and Scoped do not mix directly:** the DbContext is Scoped (one per request), but this singleton lives forever. To touch the DB from the background task it creates **its own scope** with `IServiceScopeFactory` and pulls a fresh `IMediaItemService` from it. .NET rule: a singleton never captures scoped services in its constructor (the container in fact forbids it).
- **Inactivity watchdog** (PRD 4.5): a parallel task watches the timestamp of the last progress; if 60 s pass with no advance, it cancels the download and reports it as a network failure — so a hung yt-dlp does not leave the app "downloading…" forever.

**RF-D08 guarantee (nothing half-done):** each download uses its own temporary subfolder (`descargas_tmp/<guid>/`) that is deleted on finish, cancel or failure; orphans from an abrupt shutdown are cleaned on app startup. The file is only **moved** into the category folder after being fully downloaded, reusing v1.1's link→video conversion ([MediaItemService.ConvertLinkFromLocalFileAsync](backend/MediaOrganizer.Application/Services/MediaItemService.cs)).

---

## 35. Metadata extraction, linked tokens and a throttled batch

*Added in v1.3 for the "Publication date" PRD. Why: the publication date is not in the URL — it lives on the platform and has to be queried over the network.*

**What it is.** Three techniques that hold up the feature:

1. **Metadata extraction without downloading** ([MetadataExtractor.cs](backend/MediaOrganizer.Infrastructure/Services/MetadataExtractor.cs)): it reuses the same yt-dlp from v1.2 but with `--dump-single-json --skip-download` — it returns a JSON with `upload_date`/`timestamp` **without downloading the video**. It is parsed with `System.Text.Json`. As a fallback for links that are not videos, an `HttpClient` fetches the HTML and a regex reads the Open Graph meta tags (`article:published_time`, `datePublished`). All behind the [IMetadataExtractor](backend/MediaOrganizer.Application/Interfaces/IMetadataExtractor.cs) port which — like the downloader — **does not throw on failures**: it returns `Fetched / WithoutDate / Failed`. The distinction matters: "no date" is definitive (marked as checked, not retried), "failed" is transient (retryable). That avoids blind retries (RF-FP07).

2. **A reused static `HttpClient`:** creating an `HttpClient` per query exhausts the system's sockets (a classic .NET bug). A shared **static instance** is used, with a `User-Agent` so sites do not reject the request.

3. **LINKED cancellation tokens** ([MediaItemService.GetPublishedAtAsync](backend/MediaOrganizer.Application/Services/MediaItemService.cs)): each query needs TWO reasons to cancel — its own timeout (30 s) **and** the batch cancelling it. `CancellationTokenSource.CreateLinkedTokenSource(ct)` + `CancelAfter(...)` combines both: the resulting token fires with whichever happens first. And in the extractor, that token is **registered to kill the yt-dlp process** (`ct.Register(() => process.Kill(entireProcessTree: true))`), so a cancellation does not leave an orphaned yt-dlp (a bug found while testing and fixed).

**The batch** ([DatesUpdateService.cs](backend/MediaOrganizer.Application/Services/DatesUpdateService.cs)) is the same singleton + polling pattern as the download (§34), but instead of one operation it iterates N links with a **throttle `Task.Delay` between each** (RF-FP06): querying 2000 links at once would get you blocked by the platforms. A fine detail of the loop: the `OperationCanceledException` is **not** swallowed as a "failed link" — it is left to propagate so the batch finishes cleanly as "cancelled", while any *other* error on a link is counted as failed without bringing down the whole process.

**A scope decision:** in v1 only the date is stored, even though yt-dlp's JSON also carries the title and author. Storing them (and using the real title instead of the raw URL) is an immediate v2 candidate — the network cost is already paid in the same call.

---

## 36. Recursive traversal, tree cleanup and the app's trash

*Added in v1.4 for the "Recursive inbox and app-owned trash" PRD. Why it changed: files nested in subfolders were invisible (the scan was single-level), and the user preferred their own discard queue instead of the Windows Recycle Bin.*

**Recursive traversal (RF-REC01).** A single parameter change enables it: `Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)` in [FileSystemService.cs](backend/MediaOrganizer.Infrastructure/Services/FileSystemService.cs) — from "top level only" to "the whole tree". It is still *lazy* (it does not load everything into memory), and since the disk↔DB synchronization always compared **full paths**, the rest of the system needed no changes. Lesson: when the design uses full identifiers from day one, extending the scope is almost free.

**The consequence that did require design — exclusions (RF-REC05):** with recursion, if the organized folder were inside the inbox, the app would *re-scan what is already classified*. Two defences: [InboxService](backend/MediaOrganizer.Application/Services/InboxService.cs) filters out everything under the organized or trash folders, and [SettingsService](backend/MediaOrganizer.Application/Services/SettingsService.cs) outright refuses to configure the organized folder inside the inbox (validating an impossible configuration away is better than handling it).

**Empty-folder cleanup (RF-REC03/REC04).** `CleanEmptyFolders(folder, root)` climbs the tree deleting empty folders with THREE safeguards: (1) it checks `EnumerateFileSystemEntries().Any()` before deleting; (2) `Directory.Delete(recursive: false)` **throws** if the folder has content — a second safeguard against race conditions; (3) comparing the paths against the root stops the climb before touching the inbox itself. An ordering detail: the cleanup runs **after** the DB is confirmed ([MediaItemService](backend/MediaOrganizer.Application/Services/MediaItemService.cs)) — if it ran before and the DB failed, the rollback (moving the file back) would have no folder to return to. And it is *cosmetic*: it goes in a try/catch that never breaks the main operation.

**The app's own trash (RF-DEL01).** "Delete" stopped being `SendToRecycleBin` and became the same old `MoveFile` towards the "Para eliminar" folder — **reuse**: it inherits the "never overwrite" anti-collision rule for free. The effective path is computed in ONE place (`EffectiveToDeletePath`: the configured one or the `{organized}\_Para eliminar` default), and [TrashService](backend/MediaOrganizer.Application/Services/TrashService.cs) is a small, focused service (SRP): info, open in Explorer, and "Vaciar" — which uses the old `SendToRecycleBin` as a safety net (Windows Recycle Bin = recoverable). The original PRD's principle is preserved: **the app never deletes permanently**; now the user also controls the *when*.

---

## 37. Dynamic per-request connection, and application vs. business state

*Added in v1.5 for the "Workspaces" PRD. Why it changed: the user wanted several independent libraries (other videos, other data), choosing which one to use from within the app, without restarting.*

**What it is (dynamic connection).** Up to v1.4, the connection string was fixed ONCE at startup (`AddDbContext(options => UseSqlite(fixedConnectionString))`). v1.5 uses the overload that receives the `IServiceProvider`: **every request** resolves the connection by asking the workspace registry ([DependencyInjection.cs](backend/MediaOrganizer.Infrastructure/DependencyInjection.cs)). Since the `DbContext` is Scoped (one per request), activating another workspace makes the following requests open the new DB — a **hot library switch**. Activating = updating the registry + `Migrate()` + idempotent backfills ([WorkspacesService.cs](backend/MediaOrganizer.Application/Services/WorkspacesService.cs)) — activating a workspace IS a "startup" of that library.

**What it is (application vs. business state).** The workspace list **cannot live in the DB**: it is what decides WHICH DB to use! It lives in `espacios.json` next to the app ([JsonWorkspaceRegistry.cs](backend/MediaOrganizer.Infrastructure/Services/JsonWorkspaceRegistry.cs)), behind the [IWorkspaceRegistry](backend/MediaOrganizer.Application/Interfaces/IWorkspaceRegistry.cs) port. It is the same distinction as the `tools/` binaries: things belonging to the app, not to a library. On the first startup the registry is seeded with "Personal" → the DB from `appsettings.json` (full compatibility: the connection string becomes just a seed).

**Three security/robustness details worth studying:**
- **Tokens tied to their workspace:** both DBs usually have a user with id 1, so a "Personal" JWT would authenticate in "Trabajo". It was solved with a `workspace` claim in the token ([JwtTokenGenerator.cs](backend/MediaOrganizer.Infrastructure/Services/JwtTokenGenerator.cs)) validated against the active workspace in `OnTokenValidated` ([Program.cs](backend/MediaOrganizer.API/Program.cs)): a token from another workspace → 401 → login. Sessions do not cross.
- **Blocking on operations in progress (RF-E08):** a background download would open a scope AFTER the switch and write to the wrong DB; `WorkspacesService` rejects the switch if a download or batch is active.
- **SQLite pools:** pooled connections keep previous workspaces' `.db` files open (you could not delete a removed workspace's file). On activation `SqliteConnection.ClearAllPools()` is called ([DbMigrator.cs](backend/MediaOrganizer.Infrastructure/Services/DbMigrator.cs)). This one was found **while testing**, not compiling: the `rm` of the test file failed with "Device or resource busy".

**The folder marker (RF-E09).** A workspace cannot see the other workspaces' DBs, so the "this folder is already used by another workspace" validation is done with a `.organizador-espacio` file written inside the inbox/organized folder when saving the settings ([SettingsService.cs](backend/MediaOrganizer.Application/Services/SettingsService.cs)): if the marker names another workspace → 409 with the owner and a suggestion; the frontend offers "continue anyway" by resending with the confirmation set (two requests, the warn-confirm pattern). The inbox scan excludes the marker.

> ⚠️ **What v1.10 revealed here (§41):** `espacios.json` is read by **property name**. Renaming the C# properties without migrating the file would have made the registry fall back to the *seed* — **losing the "videos" workspace**.

---

## 38. Re-renders in React: React.memo and a render window

*Added in v1.6, prompted by a real problem reported by the user: typing in the inbox description was slow. The project's best performance case study.*

**The mental model you need.** In React, when a state changes (`useState`), **the whole component holding it re-runs and re-renders, including its children**. Normally that is cheap and unnoticeable. It becomes expensive when (a) the state changes very frequently and (b) the component contains something big.

**The bug, step by step.** The description text lives as `InboxPage` state (necessary: the Classify button reads it). Every keystroke → `setDescription` → a re-render of the WHOLE page… which included the navigation strip with **one button per inbox item**. With 5 test items: invisible. With the user's ~2,000 real ones: ~2,000 Mantine buttons redrawn **per keystroke**. The lesson: *rendering performance problems are proportional to the data — you have to test with real volume* (the same lesson as the project's memory: bugs show up while running, not while compiling).

**Fix 1 — `React.memo`** ([InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx), the `InboxStrip` component): wraps a component so it **only** re-renders if its props change (a shallow comparison). The strip receives `items`, `index` and `goTo`; while you type, none of them change → React skips the whole strip. **A subtle requirement:** `goTo` must have a stable identity across renders — and it does, because `useInbox` creates it with `useCallback` (§21). Without that `useCallback`, the memo would be useless: the prop would "change" on every render. That is how the pieces connect: `useCallback` was not decorative, it was the precondition for memoizing later.

**Fix 2 — a render window:** even without typing, mounting 2,000 buttons is useless DOM (nobody scrolls 2,000 chips). The strip now draws ~25 around the current item, with "… +N" ends that jump 25 at a time. It is the simple version of what libraries call *virtualization* (react-window, etc.) — for a navigation strip, a fixed window is enough and adds no dependencies.

**Measurement (with the real 2,027-item inbox):** buttons in the DOM: ~2,040 → **22**; simulated typing of 61 keys: **12.3 ms per keystroke** — under the ~16 ms of a frame at 60 fps, i.e. smooth typing.

**When to apply this (a practical rule):** if typing in an input feels slow, it is almost never the input — look for which component holds that state and what BIG thing it is re-rendering as a knock-on effect. The typical ways out, from simplest to most complex: memoize the big thing (`React.memo` + stable props), push the state down into a smaller component, or virtualize the list.

---

## 39. Handles and FileShare on Windows: moving a file that is being read

*Added in v1.7, prompted by a real bug reported by the user: classifying a video while it was playing failed with "file in use". The culprit turned out to be the app itself.*

**The mental model.** When a program opens a file on Windows it gets a **handle**, and when opening it, it declares with `FileShare` what it allows OTHERS to do while it holds it open: `Read` (read it), `Write` (write it), `Delete` (delete **or rename/move** it — a move is a rename). If someone attempts an operation not shared by some open handle, Windows rejects it with "the file is in use".

**The bug, step by step.** To play a video, [MediaController.cs](backend/MediaOrganizer.API/Controllers/MediaController.cs) streams it to the browser — that is, the backend holds a read handle open for the whole duration of playback (and the buffer). That handle was opened by ASP.NET's `PhysicalFile(...)` with `FileShare.ReadWrite`… **without `Delete`**. So the classification's `File.Move` — executed by the same backend, a couple of seconds later — collided with the streaming's handle: a **self-lock**. The PRD 8.4 "file in use" detector worked perfectly; it was just that the "other program" was us.

**The fix.** Open the stream ourselves declaring the full sharing:

```csharp
new FileStream(path, FileMode.Open, FileAccess.Read,
    FileShare.ReadWrite | FileShare.Delete,   // ← Delete is the key
    bufferSize: 64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
```

and serve it with `File(stream, contentType, enableRangeProcessing: true)` — which preserves the range requests (§18) just like `PhysicalFile`; the only thing that changed is **how** the file is opened.

**The elegant detail (verified live):** when the file is moved with the stream open, playback **does not cut off** — on Windows the handle points at the file, not at its path, so it "follows" the renamed file. In the test: a video was classified with a slow stream halfway through → 200, the file appeared in its category, and the stream finished reading without error.

**Three lessons:**
1. "File in use" is not always another program: **look for yourself first** (who else in MY process holds a handle on this?).
2. Framework helpers (`PhysicalFile`) come with reasonable defaults but not always the ones your case needs; knowing what they do inside (which `FileShare` they use) is what lets you diagnose.
3. The PRD 8.4 error message still makes sense: it now only fires on real **external** locks (the video open in VLC, for example) — which is what it was always meant to cover.

---

## 40. UI preferences in localStorage and derived state with useMemo

*Added in v1.8 (the category icons + quick classify PRD). A good example of where each kind of state lives and how values are derived without re-querying.*

**Where each piece of data lives (the underlying decision).** The feature added three new "states" and each went to its natural place:
- The **category's emoji** is business data → the **DB** (the `Icon` column, [Category.cs](backend/MediaOrganizer.Domain/Entities/Category.cs)); it travels in the DTO like any other field.
- The **"quick classify" toggle** and the **button order** are *interface* preferences, not business ones → **localStorage** ([InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx)). It makes no sense to migrate them to the DB or sync them between workspaces: they belong to "this browser, this user". The same distinction as §37 (app vs. business state), now on the frontend side.

**Persisting to localStorage with hooks.** The pattern: read the initial value in `useState`'s *initializer* (a function, to read it only once) and write it with a `useEffect` that depends on that state:
```tsx
const [quick, setQuick] = useState(() => localStorage.getItem('classify_quick') === '1');
useEffect(() => { localStorage.setItem('classify_quick', quick ? '1' : '0'); }, [quick]);
```

**Derived state, not duplicated.** The button order is NOT stored as a second list in state (that would force re-syncing it every time the categories or the criterion change). It is **derived** with `useMemo` from the two sources of truth (the categories and the ordering criterion):
```tsx
const sortedCategories = useMemo(() => {
  const copy = [...categories];
  copy.sort(order === 'mostused' ? ... : (a, b) => a.name.localeCompare(b.name));
  return copy;
}, [categories, order]);
```
`useMemo` recomputes only when a dependency changes; between identical renders it returns the same list (avoiding a re-sort on every keystroke). General rule: **if a value can be computed from others you already have, derive it — do not keep it in a parallel state** (a copy that goes out of sync is a source of bugs).

**The quick-mode logic, in one readable line.** `const quickActive = quick && isVideo;` concentrates the PRD's rule (the mode only applies to videos, RF-IC05/06) into a single derived value that governs everything: whether the toggle can be edited, whether clicking a category classifies or just selects, and whether the big Classify button is shown. One domain concept → one name → used in several places, instead of repeating `quick && current?.type === 'video'` all over.

---

## 41. Renaming a live system: data migrations and language as a layer

**What it is.** v1.10 renamed the entire system from Spanish to English — code, DB schema and HTTP contract — with **15,151 real items** inside and without losing a single one. It is not a library concept, but a technique: how you change something cross-cutting in a system that already has data and users.

**Why it matters.** It is the kind of change that looks mechanical (*"find and replace"*) and is not, because it touches four layers that synchronize themselves **only if you synchronize them**: the code, the database, the contract with the frontend, and the already-stored data.

### 41.1 A schema migration EF cannot write

EF's scaffolding compares the new model against the previous snapshot. Faced with a rename it sees *"the `Categorias` table disappeared, `Categories` appeared"* and generates `DropTable` + `CreateTable`. **That deletes the data.**

The solution is to write the body by hand with the operations that do preserve data, keeping the autogenerated parts that are useful (the `.Designer.cs` and the snapshot):

```csharp
migrationBuilder.RenameTable(name: "Categorias", newName: "Categories");
migrationBuilder.RenameColumn(name: "Tipo", table: "Items", newName: "Type");
```

**A non-obvious detail:** `MediaItem`'s table is called `Items`, not `MediaItems`. EF takes the name from the **`DbSet`**, not from the type.

See [the migration](backend/MediaOrganizer.Infrastructure/Migrations/20260716181758_RenombradoEsquemaIngles.cs).

### 41.2 The schema is not the only thing to migrate: the DATA too

This is the trap. The enums are persisted with `HasConversion<string>()`, so what is stored is not a number: it is **the enum member's name**.

```csharp
e.Property(i => i.Type).HasConversion<string>();  // stores "Imagen", not 2
```

Renaming `ItemType.Imagen` → `ItemType.Image` changes the code, but the 15,151 rows still say `'Imagen'` — and EF throws when materializing them. The migration must carry **data SQL** as well as schema SQL:

```csharp
migrationBuilder.Sql("UPDATE Items SET Type = 'Image' WHERE Type = 'Imagen';");
```

> **The `;` is not decorative.** EF appends the terminator to the operations it generates itself, but it inserts the text of `Sql(...)` **verbatim**. Without the `;`, `dotnet ef migrations script` produces invalid SQL. With `database update` you do not notice (each command is sent separately), so the failure shows up exactly when you were about to deploy.

**The general lesson:** a value conversion (`HasConversion`, serialized JSON, enums as text) turns any code rename into a **data migration**. If something is stored as text derived from a name, that name is part of the schema even if it does not look like it.

### 41.3 Language is a layer with its own boundary

The convention adopted — **code in English, comments and UI in Spanish** — forces you to decide, for every string, which side it is on. And the tools cannot do it:

A `sed 's/\bestado\b/status/g'` does not distinguish a variable from a button's text. Real result in v1.10: `"Cola de pending"`, `"📅 Actualizar dates"`, `"Convertir en video y classify"` — **everything compiled and `tsc` passed clean**, because nobody reviews the contents of strings.

**What worked** (see also [COMANDOS §14.7](COMANDOS.md#147-el-bug-que-ningún-compilador-vio)):
1. Rename **only compound identifiers** with `sed` (`_estadoDescarga`, `LimpiarOrigenSiQuedoVacio`): they do not appear in Spanish prose.
2. The ambiguous terms (`estado`, `nombre`, `ruta`), by hand.
3. After every replacement, review the diff **filtering only comments and strings**.
4. At the end, a sweep looking for **English words inside Spanish text** — which is exactly what a compiler will never see.

### 41.4 Inventorying what you do not suspect

The initial inventory searched for a word list (`categoria`, `nombre`, `ruta`…) and **skipped a whole file**: `Pbkdf2PasswordHasher.cs`, with `Iteraciones`, `TamanoSal`, `sal`, `partes`, `hashEsperado`. None of those words were on the list.

**The lesson:** to answer *"is anything left?"*, extract **all** the identifiers and filter afterwards. Searching for what you expect to find only confirms your suspicions.

> A note on derived data: the password hash is stored as `{iterations}.{salt}.{hash}` — what is stored is the **value** `100000`, not the constant's name. That is why renaming `Iteraciones` → `Iterations` does **not** invalidate the passwords. Knowing what gets stored (a value vs. a name) is the difference between a safe rename and a data migration.

---

## 42. Previewing without opening: decorator, pure policy and honest data

**Which feature.** v1.11: when a link is shown in the inbox, the app asks by
itself what is on the other side — thumbnail, title, duration, channel — and
whether the content is still alive. The user stops opening links only to find
out they are dead.

### 42.1 The DECORATOR pattern (and why the cache is not inside the service)

**What it is.** A class that **implements the same interface** as another one
and at the same time **wraps it**, adding behaviour without modifying it.

**Where.** [CachedLinkPreviewFetcher.cs](backend/MediaOrganizer.Infrastructure/Services/CachedLinkPreviewFetcher.cs)
implements `ILinkPreviewFetcher` and takes another `ILinkPreviewFetcher` in its
constructor. Whoever asks for the interface gets the cache; the cache checks its
dictionary and, on a miss, delegates to the real one.

**Why this and not an `if` inside `LinkPreviewFetcher`.** These are two
responsibilities that change for different reasons: *how a site is queried* and
*how long the answer is worth remembering*. Kept apart, `LinkPreviewFetcher` has
not a single line of caching, and removing the cache means deleting one line
from the DI registration. It is SOLID's "O" in its most concrete form: the
behaviour was extended without modifying the existing class.

**Wired by hand** ([DependencyInjection.cs](backend/MediaOrganizer.Infrastructure/DependencyInjection.cs)):
.NET's native container cannot register decorators, so the factory is written
explicitly. Scrutor would do it in one line, but that would be a new library for
three lines of code — the project's rule is the simplest tool that does the job.

### 42.2 Pure policy again (and why a v1.2 table moved house)

`LinkPreviewMapper` and `YtDlpErrorClassifier` touch no network, disk or DB: an
enum or a string goes in, a verdict comes out. They can be tested without
yt-dlp installed.

The interesting part is where `YtDlpErrorClassifier` came from: the table that
translates yt-dlp errors **already existed** since v1.2, inside
`YtDlpDownloader`. The preview needed exactly the same table. Copying it would
have produced two lists that drift apart the first time a platform changes an
error message, and "private" would read differently depending on who asked. It
was extracted into Application and now has two consumers. Same story with
`OpenGraphReader`, extracted from `MetadataExtractor` (v1.3) because the preview
needs the title and thumbnail from the **same HTML**, not just the date.

> **The lesson:** when a new feature needs something that already exists buried
> in an old class, the answer is almost never to copy it. The PRD asked for this
> explicitly ("existing infrastructure this PRD reuses, do NOT rebuild"), and
> this is what it looks like in practice.

### 42.3 Honest data beats complete data

The most important design decision of this phase is not technical. The user's
question when reviewing the inbox is **"is this link still alive?"**, not "can I
download it?". They are different, and confusing them does damage:

- A **DRM** video (`NotAllowed`) cannot be downloaded, but the link opens
  perfectly. Flagging it ⛔ would make the user delete a healthy link.
- A **network** failure says nothing about the link, only about the connection.

That is why **only `PrivateOrDeleted` earns the ⛔**, and everything doubtful
falls into ❓. When in doubt, do not opine: the user opens the link and decides,
which is exactly what they did before this feature. An honest ❓ takes nothing
away from them; a false ⛔ costs them a link.

The same criterion explains **why ❓ results are not cached**: a "we could not
tell" is precisely the case the user will want to retry. If it were cached,
"Retry" would return the same stored failure without touching the network — a
button that lies.

### 42.4 Cancelling what is no longer being looked at

The query takes 2–5 s and the inbox is browsed quickly. Without cancellation,
moving through ten links would leave ten yt-dlp processes querying sites nobody
is looking at. Three chained pieces:

1. **Frontend** ([useLinkPreview.ts](frontend/src/features/inbox/useLinkPreview.ts)):
   the `useEffect` cleanup calls `controller.abort()` when the item changes. The
   `active` flag also prevents the classic race — two slow responses arriving out
   of order, the older one overwriting the newer.
2. **Controller**: `CancellationToken` as an action parameter; ASP.NET cancels it
   by itself when the browser aborts the call.
3. **Application** ([LinkPreviewService.cs](backend/MediaOrganizer.Application/Services/LinkPreviewService.cs)):
   `CreateLinkedTokenSource` combines that token with the 15 s timeout, and when
   either fires the yt-dlp process and its tree are killed.

### 42.5 When the HTTP status lies

See [COMANDOS.md, bug 12](COMANDOS.md). Facebook answers **200** while serving
its login wall: 200 means "I returned you a page", not "I returned you the page
you asked for". Detection inspects the title and is, admittedly, a fragile
heuristic — recorded as such in the snapshot so nobody discovers it by surprise
six months from now.

---

## Appendix: recorded scope decisions

| Decision | Resolution |
|---|---|
| JWT even though the PRD excluded it from v1 | Included on an explicit request (educational value) |
| Inbox/organized paths | Configurable from the UI, persisted in the DB (RF-01) |
| Categories | One per item only (consistent with physical folders) |
| Links | Manual pasting **and** importing WhatsApp's `.txt` export |
| Frontend global state | Context API, no Zustand (justified in §23) |
| DTO mapping | Manual with extension methods, no AutoMapper (§7) |
| Recycle Bin | Microsoft.VisualBasic FileIO (§19) |
| UI library | Mantine, chosen over React-Bootstrap and MUI (§27) |
| Extra libraries approved | react-router-dom, Microsoft.VisualBasic and Mantine |
| **v1.1** — Voice dictation | The base dictation PRD did not exist; a field + dictation were implemented with the native Web Speech API (consulted). The only feature that requires internet (§30) |
| **v1.1** — Choosing a link's video | The browser's picker/upload: the real flow is "I download manually → I come back → I attach". Local preview without uploading; the original stays where it was (§31) |
| **v1.1** — Tags | Global (not per category), following the PRD's own proposal; "hashtag" and "etiqueta" as dictation words |
| **v1.1** — Reclassifying and the description | The "null = do not touch, empty = delete" convention, so descriptions are not lost when reclassifying from the library |
| **v1.1** — Phase 2 of the format PRD | DB schema only (CamposCategoria/ItemValoresCampo), no UI — exactly as the PRD asks (RF-F09) |
| **v1.2** — Download engine | yt-dlp + ffmpeg in `tools/` inside the project (consulted): without touching the system, reversible (§33) |
| **v1.2** — Duplicate cleanup | Only on demand via the button, never automatic (consulted); the oldest is kept (the PRD's proposal) |
| **v1.2** — Download quality | 1080p cap (the PRD's proposal accepted), 500 MB and a 60 s timeout, configurable in appsettings |
| **v1.2** — NormalizedUrl | Explicit assignment (not automatic in SaveChanges) so it does not clash with the UNIQUE index on unrelated updates (§32) |
| **v1.3** — Publication date | Via yt-dlp metadata + an Open Graph fallback, no new library; only the date in v1 (title/author to v2) (§35) |
| **v1.3** — Dates batch | Only on demand, with a throttle between links so as not to trigger blocks; it does not retry the "no date" ones, but it does retry those that fail due to network |
| **v1.4** — Deletion strategy | The app's own "Para eliminar" folder instead of the Windows Recycle Bin (consulted); the user empties it manually; "Vaciar → Papelera" as a safety net (§36) |
| **v1.4** — Empty inbox subfolders | Removed after classifying/deleting, only if they were left empty (consulted); never with content, never the root (§36) |
| **v1.4** — Organized inside the inbox | Forbidden by validation: the recursive scan would re-read it (§36) |
| **v1.5** — Workspace entry flow | Pick the workspace IN the login → that workspace's credentials → enter (decided by the user); the `.bat`/environment variables from the v1 proposal were dropped (§37) |
| **v1.5** — Folders shared between workspaces | Warn naming the owner + suggest another folder + continue only on confirmation (decided by the user) |
| **v1.5** — Removing workspaces | Only removed from the list; the `.db` and the folders are never deleted automatically |
| **v1.8** — Category icons | An emoji assignable per category (consulted), with a curated-palette picker and no new library (§40) |
| **v1.8** — Button order | Alphabetical by default + a "Más usadas" control; "last used" dropped because it breaks muscle memory (consulted) |
| **v1.8** — Classify preferences | The quick toggle and the order in localStorage (interface, not business); quick mode only applies to videos (§40) |
| **v1.10** — Code language | English in code, schema and HTTP contract; Spanish in educational comments and the UI; bilingual documentation (decided by the user) (§41) |
| **v1.10** — Schema migration | Written by hand with `RenameTable`/`RenameColumn`: EF's scaffolding generated `DropTable`+`CreateTable` and would have deleted the 15,151 items (§41.1) |
| **v1.10** — Proper nouns | NOT translated: `Organizador`/`MediaOrganizer`, `organizador.db`, `espacios.json`, `_Para eliminar`, `.organizador-espacio` and the `organizador_token`/`organizador_email` keys. They are the product's name or files that already exist on the user's disk |
| **v1.10** — Dictation words | `hashtag` and `etiqueta` stay in Spanish in `DICTATION_REGEX`: they are what the user **pronounces**, not code |
| **v1.10** — Historical "what's new" | The v1.1–v1.9 sections keep the names of their time (they are the record of what happened); the GUIA-TECNICA carries the mapping table |
| **v1.10** — Bilingual documentation | One `.en.md` per document (decided by the user), accepting the risk of two copies drifting — the same risk the methodology warns about |
| **v1.11** — Automatic preview, not on demand | The preview fires by itself when the link is shown (PRD proposal accepted). Alternative: a "Preview" button. Automatic was chosen for convenience and is **explicitly reversible**: if the 2–5 s become annoying, drop the `useEffect` trigger and keep the button (§42) |
| **v1.11** — Preview metadata NOT persisted | Shown and cached in memory only; **no migration**. Alternative: a new column/table, rejected to avoid growing the schema and because availability expires quickly: persisting it would serve stale data wearing a fresh face (§42) |
| **v1.11** — Remote thumbnail, not downloaded | The `<img>` points at the site's URL. Alternative: caching on disk, rejected because it touches the user's disk and spends space on ephemeral data |
| **v1.11** — yt-dlp primary, Open Graph fallback | A single flow covers rich metadata (duration, channel) and availability, reusing `DownloadErrorType`. Rejected alternative: an embedded player (oEmbed/iframe), fragile per platform (only YouTube is reliable) |
| **v1.11** — Only `PrivateOrDeleted` earns ⛔ | The user's question is "is this link still alive?", not "can I download it?". A DRM video cannot be downloaded but the link opens fine; flagging it ⛔ would make the user delete healthy links. When in doubt, ❓ (§42) |
| **v1.11** — ❓ results are not cached | An "unknown" is exactly what the user will want to retry; caching it would make "Retry" return the same stored failure without touching the network — a button that lies. Only conclusive verdicts are cached (§42) |
| **v1.11** — Login wall by heuristic | Facebook/Instagram answer 200 while serving their login screen, so the HTTP status is not enough and the title has to be inspected. Fragile by design and documented as such in the snapshot (§42, bug 12) |
| **v1.11** — Cache decorator wired by hand | .NET's native container has no decorator registration; Scrutor would do it in one line but that is a new library for three lines of factory code. Wired by hand in `AddInfrastructure` (§42) |
