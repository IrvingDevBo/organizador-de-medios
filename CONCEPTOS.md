# 📚 CONCEPTOS.md — Guía de conceptos, patrones y tecnologías del proyecto

> 🇬🇧 English version: [CONCEPTOS.en.md](CONCEPTOS.en.md)

Cada sección explica: **qué es** el concepto, **dónde se aplicó** (archivo concreto), **por qué se eligió** y **cómo usarlo**. Los archivos citados tienen además un comentario educativo en el punto exacto donde se aplica el concepto.

> 🔤 **Nota v1.10.** El código está en **inglés**; los comentarios educativos y la interfaz siguen en **español**. Los ejemplos de este documento usan los nombres actuales. Las secciones de historia (§10–14 de [ARQUITECTURA](ARQUITECTURA.md), Novedades v1.1–v1.9 de la [GUIA-TECNICA](GUIA-TECNICA.md)) conservan los nombres de su época a propósito.

---

## Índice

**Arquitectura y patrones (backend)**
1. [Clean Architecture](#1-clean-architecture)
2. [Principios SOLID](#2-principios-solid)
3. [Inyección de dependencias (DI)](#3-inyección-de-dependencias)
4. [Patrón Repository](#4-patrón-repository)
5. [Generics](#5-generics)
6. [Patrón Unit of Work](#6-patrón-unit-of-work)
7. [DTOs y mapeo manual](#7-dtos-y-mapeo-manual-sin-automapper)
8. [FluentValidation](#8-fluentvalidation)
9. [Middleware y manejo global de excepciones](#9-middleware-y-manejo-global-de-excepciones)
10. [async/await](#10-asyncawait)
11. [Options Pattern](#11-options-pattern)
12. [Interfaces como contratos / puertos](#12-interfaces-como-contratos)

**Persistencia y seguridad (backend)**
13. [EF Core Code First + migraciones + SQLite](#13-ef-core-code-first--migraciones--sqlite)
14. [JWT (JSON Web Tokens)](#14-jwt-json-web-tokens)
15. [Hashing de contraseñas (PBKDF2)](#15-hashing-de-contraseñas-pbkdf2)
16. [Swagger / OpenAPI](#16-swagger--openapi)
17. [CORS](#17-cors)
18. [Streaming con Range Requests](#18-streaming-con-range-requests)
19. [Microsoft.VisualBasic — papelera de Windows](#19-microsoftvisualbasic--papelera-de-windows)

**Frontend (React)**
20. [Arquitectura por features](#20-arquitectura-por-features)
21. [Componentes funcionales y hooks](#21-componentes-funcionales-y-hooks)
22. [Custom hooks](#22-custom-hooks)
23. [Context API (y por qué no Zustand)](#23-context-api-y-por-qué-no-zustand)
24. [axios e interceptores](#24-axios-e-interceptores)
25. [react-router-dom y rutas protegidas](#25-react-router-dom-y-rutas-protegidas)
26. [TypeScript como contrato del frontend](#26-typescript-como-contrato-del-frontend)
27. [Mantine — librería de componentes UI](#27-mantine--librería-de-componentes-ui)

**🆕 Agregados en v1.1 (features de descripción, búsqueda y link→video)**
28. [Relación muchos-a-muchos en EF Core (etiquetas)](#28-relación-muchos-a-muchos-en-ef-core-etiquetas)
29. [Normalización Unicode y columnas sombra (búsqueda sin acentos)](#29-normalización-unicode-y-columnas-sombra)
30. [Web Speech API (dictado por voz)](#30-web-speech-api-dictado-por-voz)
31. [Debounce, multipart/form-data y object URLs](#31-debounce-multipartform-data-y-object-urls)

**🆕 Agregados en v1.2 (features de duplicados y descarga directa)**
32. [Normalización de URLs, restricción UNIQUE y backfill de datos](#32-normalización-de-urls-restricción-unique-y-backfill-de-datos)
33. [Procesos externos: yt-dlp desde .NET](#33-procesos-externos-yt-dlp-desde-net)
34. [Singleton con estado y polling (descargas en segundo plano)](#34-singleton-con-estado-y-polling-descargas-en-segundo-plano)

**🆕 Agregado en v1.3 (fecha de publicación)**
35. [Extracción de metadatos, tokens enlazados y lote con throttle](#35-extracción-de-metadatos-tokens-enlazados-y-lote-con-throttle)

**🆕 Agregado en v1.4 (inbox recursivo y papelera propia)**
36. [Recorrido recursivo, limpieza de árboles y la papelera de la app](#36-recorrido-recursivo-limpieza-de-árboles-y-la-papelera-de-la-app)

**🆕 Agregado en v1.5 (espacios de trabajo)**
37. [Conexión dinámica por petición y estado de aplicación vs. de negocio](#37-conexión-dinámica-por-petición-y-estado-de-aplicación-vs-de-negocio)

**🆕 Agregado en v1.6 (fix de rendimiento)**
38. [Re-renders en React: React.memo y ventana de renderizado](#38-re-renders-en-react-reactmemo-y-ventana-de-renderizado)

**🆕 Agregado en v1.7 (fix del auto-bloqueo)**
39. [Handles y FileShare en Windows: mover un archivo que se está leyendo](#39-handles-y-fileshare-en-windows-mover-un-archivo-que-se-está-leyendo)

**🆕 Agregado en v1.8 (categorías-icono y clasificación rápida)**
40. [Preferencias de UI en localStorage y estado derivado con useMemo](#40-preferencias-de-ui-en-localstorage-y-estado-derivado-con-usememo)
41. [Renombrar un sistema vivo: migraciones de datos y el idioma como capa](#41-renombrar-un-sistema-vivo-migraciones-de-datos-y-el-idioma-como-capa) 🆕

---

## 1. Clean Architecture

**Qué es.** Organización del backend en capas concéntricas donde las dependencias apuntan siempre hacia adentro: `API → Infrastructure → Application → Domain`. El núcleo (Domain) no conoce frameworks; los detalles (BD, disco, JWT) viven en el borde.

**Dónde.** Los 4 proyectos de `backend/`:
- [MediaOrganizer.Domain](backend/MediaOrganizer.Domain/MediaOrganizer.Domain.csproj) — entidades, enums, interfaces. Cero paquetes externos.
- [MediaOrganizer.Application](backend/MediaOrganizer.Application/MediaOrganizer.Application.csproj) — servicios (casos de uso), DTOs, validadores.
- [MediaOrganizer.Infrastructure](backend/MediaOrganizer.Infrastructure/MediaOrganizer.Infrastructure.csproj) — EF Core, disco, JWT, hashing.
- [MediaOrganizer.API](backend/MediaOrganizer.API/MediaOrganizer.API.csproj) — controladores, middleware, arranque.

**Por qué.** Puedes cambiar SQLite por otra BD, o el JWT por otro esquema, tocando solo Infrastructure. La lógica de negocio (ej. "nunca sobrescribir al mover") es testeable sin levantar un servidor ni una BD.

**Cómo usarla.** Regla mental: *¿este código habla de "organizar medios"? → Domain/Application. ¿Habla de SQL, HTTP, disco o tokens? → Infrastructure/API.* Si un `using` de EF Core aparece en Application, algo está mal.

---

## 2. Principios SOLID

**Qué son.** Cinco principios de diseño orientado a objetos.

| Letra | Principio | Dónde se ve en este proyecto |
|---|---|---|
| **S** — Responsabilidad única | Cada clase, una razón para cambiar | [FileSystemService.cs](backend/MediaOrganizer.Infrastructure/Services/FileSystemService.cs) solo toca disco; [AuthController.cs](backend/MediaOrganizer.API/Controllers/AuthController.cs) solo traduce HTTP; la validación vive aparte en [Validators/](backend/MediaOrganizer.Application/Validators/AuthValidators.cs) |
| **O** — Abierto/Cerrado | Extender sin modificar | [Repository.cs](backend/MediaOrganizer.Infrastructure/Persistence/Repositories/Repository.cs): los repos concretos *heredan* el CRUD y *agregan* consultas, sin tocar la clase base |
| **L** — Sustitución de Liskov | Un derivado sirve donde se espera la base | Cualquier `IRepository<T>` concreto (MediaItemRepository, CategoriaRepository…) es intercambiable donde se pida la interfaz |
| **I** — Segregación de interfaces | Contratos pequeños y específicos | [IMediaItemRepository.cs](backend/MediaOrganizer.Domain/Interfaces/IMediaItemRepository.cs) expone solo las consultas que el dominio necesita, no un `IQueryable` gigante |
| **D** — Inversión de dependencias | Depender de abstracciones | [MediaItemService.cs](backend/MediaOrganizer.Application/Services/MediaItemService.cs) usa `IFileSystemService` e `IUnitOfWork`; jamás `new FileSystemService()` ni `new AppDbContext()` |

**Por qué.** Son la base para que el código sea mantenible y testeable a medida que crece.

---

## 3. Inyección de dependencias

**Qué es.** Las clases *declaran* lo que necesitan en su constructor y un contenedor (el nativo de .NET) las construye resolviendo el grafo completo. Nadie hace `new` de sus dependencias.

**Dónde.**
- Registro: [Application/DependencyInjection.cs](backend/MediaOrganizer.Application/DependencyInjection.cs), [Infrastructure/DependencyInjection.cs](backend/MediaOrganizer.Infrastructure/DependencyInjection.cs), ensamblado en [Program.cs](backend/MediaOrganizer.API/Program.cs).
- Consumo: cualquier servicio o controlador, p. ej. [AuthService.cs](backend/MediaOrganizer.Application/Services/AuthService.cs).

**Por qué.** Desacopla (los servicios conocen interfaces, no clases), permite tests con dobles, y centraliza los **ciclos de vida**:
- `Scoped` (una instancia por request): servicios y `DbContext` — así todo el request comparte transacción.
- `Singleton` (una para toda la app): servicios sin estado como el hasher o el generador de JWT.

**Cómo usarla.** Nueva dependencia = (1) definir interfaz en Application/Domain, (2) implementarla en Infrastructure, (3) registrarla en el `DependencyInjection.cs` de su capa, (4) pedirla por constructor.

---

## 4. Patrón Repository

**Qué es.** Interponer una interfaz entre la lógica de negocio y el acceso a datos: los servicios piden "dame los links pendientes" sin saber que detrás hay EF Core y SQL.

**Dónde.** Contratos en [Domain/Interfaces/](backend/MediaOrganizer.Domain/Interfaces/IRepository.cs); implementaciones en [Infrastructure/Persistence/Repositories/](backend/MediaOrganizer.Infrastructure/Persistence/Repositories/MediaItemRepository.cs).

**Por qué.** (1) Las consultas viven en un solo lugar con nombre expresivo (`SearchClassifiedAsync`), no repetidas por los servicios. (2) La capa Application queda testeable sin BD real.

**Cómo usarlo.** ¿Consulta nueva? Agrégala a la interfaz específica (ej. `IMediaItemRepository`) y a su implementación. Evita exponer `IQueryable` — el repositorio debe devolver resultados, no queries a medio armar.

---

## 5. Generics

**Qué son.** Parámetros de tipo (`<T>`) que permiten escribir código una vez y usarlo con muchos tipos, con seguridad de compilación.

**Dónde.**
- [IRepository&lt;T&gt;](backend/MediaOrganizer.Domain/Interfaces/IRepository.cs): el contrato CRUD genérico, con la restricción `where T : class`.
- [Repository&lt;T&gt;](backend/MediaOrganizer.Infrastructure/Persistence/Repositories/Repository.cs): una sola implementación CRUD para las 4 entidades (`Context.Set<T>()` de EF también es genérico).
- En el frontend, los genéricos de TypeScript: `apiClient.get<MediaItem[]>(...)`, `useState<Category[]>([])`.

**Por qué.** Sin generics tendríamos 4 clases repo casi idénticas (duplicación) o una basada en `object` (sin tipos). Con `<T>` el compilador garantiza que `GetByIdAsync` de un repo de categorías devuelve `Category`, no "algo".

---

## 6. Patrón Unit of Work

**Qué es.** Un objeto que agrupa los repositorios y ofrece un único `SaveChangesAsync()`: todos los cambios de una operación se confirman juntos (una transacción) o no se confirman.

**Dónde.** [IUnitOfWork.cs](backend/MediaOrganizer.Domain/Interfaces/IUnitOfWork.cs) y [UnitOfWork.cs](backend/MediaOrganizer.Infrastructure/Persistence/UnitOfWork.cs).

**Por qué.** Al renombrar una categoría se actualizan la categoría **y** las rutas de todos sus items: debe ser atómico. Además simplifica la DI: los servicios reciben un `IUnitOfWork` en vez de 4 repositorios.

**Cómo usarlo.** En los servicios: mutas entidades vía `_uow.Items` / `_uow.Categories` y al final **un solo** `await _uow.SaveChangesAsync()`. Los repositorios nunca guardan por su cuenta.

---

## 7. DTOs y mapeo manual (sin AutoMapper)

**Qué es.** Un DTO (Data Transfer Object) es el objeto que viaja por HTTP, separado de la entidad de BD. El mapeo convierte entidad ↔ DTO.

**Dónde.** DTOs en [Application/DTOs/](backend/MediaOrganizer.Application/DTOs/Items/ItemDtos.cs) (como `record` de C#: inmutables, igualdad por valor). Mapeo en [MappingExtensions.cs](backend/MediaOrganizer.Application/Mapping/MappingExtensions.cs) con **métodos de extensión** (`item.ToDto()`).

**Por qué DTOs.** Nunca exponer entidades: `User` contiene `PasswordHash`; `MediaItemDto` agrega campos calculados (`previewable`, `extension`) que la entidad no tiene.

**Por qué mapeo manual y no AutoMapper (decisión consultada).** Para ~2 mapeos, AutoMapper agrega reflexión "mágica": los errores aparecen en runtime y el navegado del código se rompe. Con extensiones manuales el compilador avisa si falta un campo y el mapeo se lee línea por línea — ideal para un proyecto educativo. AutoMapper paga su costo cuando hay decenas de mapeos con convenciones uniformes.

**Cómo usarlo.** Campo nuevo en la respuesta → agrégalo al `record` del DTO y al `ToDto()`; el compilador te obliga a completar todo.

---

## 8. FluentValidation

**Qué es.** Librería de validación declarativa: cada DTO tiene una clase de reglas encadenables (`RuleFor(x => x.Email).NotEmpty().EmailAddress()`).

**Dónde.** [Application/Validators/](backend/MediaOrganizer.Application/Validators/AuthValidators.cs) (auth, categorías, items, links, configuración). Registro masivo con `AddValidatorsFromAssembly` en [Application/DependencyInjection.cs](backend/MediaOrganizer.Application/DependencyInjection.cs); auto-validación activada con `AddFluentValidationAutoValidation()` en [Program.cs](backend/MediaOrganizer.API/Program.cs).

**Por qué.** Saca la validación de los controladores (SRP), permite reglas complejas legibles (ej. en [ItemValidators.cs](backend/MediaOrganizer.Application/Validators/ItemValidators.cs): estrellas opcionales pero 1–5 *si vienen*, con `.When()`), y con la auto-validación un request inválido responde **400** antes de tocar tu código.

**Cómo usarla.** DTO nuevo → clase `AbstractValidator<MiDto>` en Validators/. Se registra sola (el escaneo del ensamblado la encuentra).

---

## 9. Middleware y manejo global de excepciones

**Qué es.** El pipeline de ASP.NET Core es una cadena de "eslabones" (middleware) que cada request atraviesa. Uno propio puede envolver a todos los demás en un try/catch.

**Dónde.** [ExceptionHandlingMiddleware.cs](backend/MediaOrganizer.API/Middleware/ExceptionHandlingMiddleware.cs), registrado **primero** en [Program.cs](backend/MediaOrganizer.API/Program.cs) (el orden del pipeline importa: excepciones → swagger → CORS → autenticación → autorización → controladores).

**Por qué.** Los servicios lanzan excepciones semánticas ([NotFoundException](backend/MediaOrganizer.Application/Common/Exceptions/NotFoundException.cs) → 404, [ConflictException](backend/MediaOrganizer.Application/Common/Exceptions/ConflictException.cs) → 409) sin saber de HTTP; la traducción ocurre en un único lugar. Errores imprevistos → 500 con mensaje genérico (nunca stack traces al cliente) y log completo en el servidor.

**Cómo usarlo.** Regla de negocio violada → `throw new ConflictException("mensaje claro para el usuario")` en el servicio. No escribas try/catch en controladores.

---

## 10. async/await

**Qué es.** Modelo asíncrono de C#: `await` suspende el método mientras espera I/O (BD, disco) y **libera el hilo** para atender otras requests; al terminar la espera, el método continúa.

**Dónde.** Toda la cadena: controladores → servicios ([AuthService.cs](backend/MediaOrganizer.Application/Services/AuthService.cs) tiene el comentario explicativo) → repositorios (`ToListAsync`, `SaveChangesAsync`). En el frontend, `async/await` sobre promesas de axios ([useInbox.ts](frontend/src/features/inbox/useInbox.ts)).

**Por qué.** Un servidor con pocos hilos puede atender muchas conexiones si no los bloquea esperando a la BD. En el navegador, es la forma natural de consumir HTTP.

**Cómo usarlo.** La asincronía es "contagiosa" hacia arriba: si llamas algo `async`, tu método también lo es y devuelve `Task<T>`. Nunca uses `.Result` o `.Wait()` (bloqueos).

---

## 11. Options Pattern

**Qué es.** Vincular una sección de `appsettings.json` a una clase tipada e inyectarla con `IOptions<T>`.

**Dónde.** [JwtSettings.cs](backend/MediaOrganizer.Application/Common/JwtSettings.cs) ← sección `"Jwt"` de [appsettings.json](backend/MediaOrganizer.API/appsettings.json), vinculada en Program.cs y consumida en [JwtTokenGenerator.cs](backend/MediaOrganizer.Infrastructure/Services/JwtTokenGenerator.cs).

**Por qué.** Evita strings mágicos (`Configuration["Jwt:Key"]`) repartidos por el código; los parámetros del token viven en una clase con nombres y tipos.

> ⚠️ **La trampa que esconde (encontrada en v1.10, ver §41):** el binding funciona **por nombre de propiedad**. Si renombras una propiedad del Options y no migras la clave del JSON, el binding cae al default **en silencio**. Es exactamente lo que había pasado con `Jwt:ExpiracionHoras` → `ExpirationHours`.

---

## 12. Interfaces como contratos

**Qué es.** Además de los repositorios, toda operación "del mundo exterior" tiene su interfaz (puerto) en Application y su implementación (adaptador) en Infrastructure.

**Dónde.** [IFileSystemService](backend/MediaOrganizer.Application/Interfaces/IFileSystemService.cs) (disco), [IJwtTokenGenerator](backend/MediaOrganizer.Application/Interfaces/IJwtTokenGenerator.cs), [IPasswordHasher](backend/MediaOrganizer.Application/Interfaces/IPasswordHasher.cs).

**Por qué.** [MediaItemService](backend/MediaOrganizer.Application/Services/MediaItemService.cs) implementa la regla más delicada del PRD (mover primero, escribir BD después, revertir si falla) contra la **interfaz** del disco: esa lógica se puede testear con un disco falso en memoria.

---

## 13. EF Core Code First + migraciones + SQLite

**Qué es.** EF Core es el ORM de .NET: mapea clases C# a tablas. *Code First* = el modelo nace en el código y las **migraciones** generan/actualizan el esquema SQL. SQLite es una BD embebida en un solo archivo.

**Dónde.**
- [AppDbContext.cs](backend/MediaOrganizer.Infrastructure/Persistence/AppDbContext.cs): DbSets + Fluent API (índices únicos, enums guardados como texto, FK con `DeleteBehavior.Restrict` que protege la regla "no borrar categorías con contenido").
- [Migrations/](backend/MediaOrganizer.Infrastructure/Migrations/): la migración `InitialCreate` generada con `dotnet ef`.
- Aplicación automática al arrancar: `db.Database.Migrate()` en [Program.cs](backend/MediaOrganizer.API/Program.cs).
- Consultas LINQ→SQL en [MediaItemRepository.cs](backend/MediaOrganizer.Infrastructure/Persistence/Repositories/MediaItemRepository.cs) (nota el patrón de **consulta componible**: los `Where` de filtros se agregan condicionalmente y EF arma un solo SQL; y `AsNoTracking()` en lecturas para rendimiento).

**Por qué SQLite.** Requisito del PRD: local-first, cero instalación, respaldo = copiar `organizador.db`.

**Cómo usarlo.** Cambias una entidad → `dotnet ef migrations add MiCambio --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API` → reinicia la API (aplica sola la migración). Configuración del modelo: siempre en `OnModelCreating` (Fluent API), no con atributos, para mantener Domain limpio.

> ⚠️ **Dos trampas que destapó v1.10 (§41):** (1) una tabla toma su nombre del **`DbSet`**, no del tipo — la tabla de `MediaItem` es `Items`; (2) ante un renombrado, el scaffolding genera `DropTable`+`CreateTable` y **borra los datos**.

---

## 14. JWT (JSON Web Tokens)

**Qué es.** Token firmado de tres partes (`header.payload.firma`). El payload lleva *claims* (id, email); la firma HMAC-SHA256 con la clave del servidor impide falsificarlo. Autenticación **sin estado**: el servidor no guarda sesiones.

**Dónde.**
- Emisión: [JwtTokenGenerator.cs](backend/MediaOrganizer.Infrastructure/Services/JwtTokenGenerator.cs) (claims `sub`, `email`, `jti`, expiración 8 h).
- Validación: configuración `AddJwtBearer` en [Program.cs](backend/MediaOrganizer.API/Program.cs) (issuer, audience, lifetime, firma).
- Protección: `[Authorize]` a nivel de clase en todos los controladores salvo [AuthController](backend/MediaOrganizer.API/Controllers/AuthController.cs) (`[AllowAnonymous]`).
- Caso especial: `/api/media` acepta el token por query string (`?access_token=`) porque las etiquetas `<video>/<img>` no pueden mandar headers — mismo mecanismo que usa SignalR (evento `OnMessageReceived`).

**Por qué.** Pedido explícito de la especificación (el PRD original lo excluía; se decidió incluirlo con fines educativos). Es el estándar de facto para APIs.

**Cómo usarlo.** Login → guardas el `token` → lo mandas en `Authorization: Bearer <token>`. En Swagger, botón **Authorize**. La clave de firma vive en appsettings.json — en producción real iría en un secreto de entorno, nunca en el repo.

> Desde v1.5 el token lleva además un claim **`workspace`** (renombrado desde `espacio` en v1.10): un token de un espacio es rechazado en otro (§37).

---

## 15. Hashing de contraseñas (PBKDF2)

**Qué es.** Guardar un *hash* irreversible de la contraseña, nunca la contraseña. PBKDF2 aplica 100.000 iteraciones de SHA-256 con una **sal** aleatoria por usuario.

**Dónde.** [Pbkdf2PasswordHasher.cs](backend/MediaOrganizer.Infrastructure/Services/Pbkdf2PasswordHasher.cs) — usa solo APIs nativas de .NET (`Rfc2898DeriveBytes`), sin librerías externas. Formato almacenado: `iteraciones.sal.hash`.

**Por qué.** La sal única anula las rainbow tables; las iteraciones encarecen la fuerza bruta; la comparación con `CryptographicOperations.FixedTimeEquals` evita *timing attacks*. Detalle extra en [AuthService.cs](backend/MediaOrganizer.Application/Services/AuthService.cs): el login falla con el mismo mensaje genérico exista o no el email (anti-enumeración de usuarios).

> **Un detalle de v1.10 que vale anotar (§41.4):** lo que se guarda es el **valor** `100000`, no el nombre de la constante `Iterations`. Por eso renombrarla **no** invalida las contraseñas existentes. Saber qué se guarda —un valor o un nombre— es la diferencia entre un renombrado seguro y una migración de datos.

---

## 16. Swagger / OpenAPI

**Qué es.** Documentación interactiva de la API generada automáticamente desde los controladores (librería **Swashbuckle**).

**Dónde.** Configurado en [Program.cs](backend/MediaOrganizer.API/Program.cs) con `AddSecurityDefinition("Bearer", ...)`: eso agrega el botón **Authorize** para probar endpoints protegidos con tu JWT. UI en http://localhost:5058/swagger.

**Por qué.** Probar la API sin escribir ni un curl, y ver el contrato completo (rutas, DTOs, códigos de respuesta) siempre actualizado.

---

## 17. CORS

**Qué es.** Mecanismo del navegador que bloquea llamadas entre orígenes distintos salvo que el servidor las permita explícitamente.

**Dónde.** Política `"Frontend"` en [Program.cs](backend/MediaOrganizer.API/Program.cs), origen permitido configurable en [appsettings.json](backend/MediaOrganizer.API/appsettings.json) (`http://localhost:5173`).

**Por qué.** En desarrollo el frontend (5173) y la API (5058) son orígenes distintos; sin CORS el navegador rechazaría todas las llamadas.

---

## 18. Streaming con Range Requests

**Qué es.** HTTP permite pedir *fragmentos* de un archivo (`Range: bytes=1000-2000`). Es lo que hace posible saltar a la mitad de un video sin descargarlo entero.

**Dónde.** [MediaController.cs](backend/MediaOrganizer.API/Controllers/MediaController.cs): `PhysicalFile(ruta, contentType, enableRangeProcessing: true)` — ASP.NET Core resuelve los ranges, ETags y el streaming desde disco sin cargar el archivo en RAM. El player del frontend es el `<video controls>` nativo de HTML5 ([MediaPreview.tsx](frontend/src/components/MediaPreview.tsx)).

> Desde v1.7 el stream se abre a mano en vez de usar `PhysicalFile`, para compartir el permiso de renombrado — ver §39.

---

## 19. Microsoft.VisualBasic — papelera de Windows

**Qué es.** `Microsoft.VisualBasic.FileIO.FileSystem` es una API **oficial de .NET** (heredada del mundo Visual Basic, pero perfectamente usable desde C#) que expone operaciones del shell de Windows, entre ellas *enviar a la papelera*.

**Dónde.** [FileSystemService.SendToRecycleBin](backend/MediaOrganizer.Infrastructure/Services/FileSystemService.cs): `FileSystem.DeleteFile(ruta, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin)`. Requiere `<TargetFramework>net8.0-windows</TargetFramework>` + `<UseWindowsForms>true</UseWindowsForms>` en el [csproj de Infrastructure](backend/MediaOrganizer.Infrastructure/MediaOrganizer.Infrastructure.csproj) (el ensamblado vive en el framework de escritorio de Windows).

**Por qué se eligió (decisión consultada).** El PRD exige que eliminar **nunca** sea permanente (RF-13 y sección 9): `File.Delete` borra para siempre. Las alternativas eran P/Invoke manual a `SHFileOperation` (código interop frágil de escribir a mano) o esta API administrada oficial. Se eligió la API oficial: una línea, mantenida por Microsoft. El costo es atar el backend a Windows — aceptable porque el PRD define la app como local para una PC Windows.

**Cómo usarla.** `RecycleOption.SendToRecycleBin` es la clave; con `DeletePermanently` sería un borrado normal. `UIOption.OnlyErrorDialogs` evita el diálogo de confirmación de Windows (la confirmación ya la pide nuestra UI).

> Desde v1.4, eliminar un item ya no usa esto: mueve el archivo a la carpeta "Para eliminar" propia de la app. Esta API se conserva para el botón "Vaciar" (§36).

---

## 20. Arquitectura por features

**Qué es.** El frontend se organiza por **funcionalidad**, no por tipo de archivo: `features/inbox/` contiene la página, el hook, el servicio y los tipos del inbox — todo junto.

**Dónde.** [frontend/src/features/](frontend/src/features/): `auth/`, `settings/`, `categories/`, `inbox/`, `links/`, `library/`. Lo transversal vive fuera: [components/](frontend/src/components/StarRating.tsx) (UI compartida), [lib/](frontend/src/lib/apiClient.ts) (API), [types.ts](frontend/src/types.ts) (modelos compartidos).

**Por qué.** Para trabajar en "links" abres una sola carpeta; borrar una feature es borrar su carpeta. La alternativa (carpetas `components/`, `hooks/`, `services/` globales) dispersa cada funcionalidad por todo el árbol.

**Cómo usarla.** Feature nueva = carpeta nueva en `features/` con sus `*Page.tsx`, `*Service.ts`, `use*.ts`. Solo "asciende" a `components/`/`lib/` lo que usan 2+ features (así llegaron ahí StarRating y MediaPreview).

---

## 21. Componentes funcionales y hooks

**Qué es.** Los componentes son funciones que devuelven JSX; los *hooks* (`useState`, `useEffect`, `useMemo`, `useCallback`) les dan estado y ciclo de vida.

**Dónde (ejemplos representativos).**
- `useState` + formulario controlado: [LoginPage.tsx](frontend/src/features/auth/LoginPage.tsx) — el estado de React es la única fuente de verdad de los inputs.
- `useEffect` para cargar datos al montar: [useCategories.ts](frontend/src/features/categories/useCategories.ts).
- `useMemo` (valores derivados) y `useCallback` (identidad estable de funciones): [useInbox.ts](frontend/src/features/inbox/useInbox.ts), [AuthContext.tsx](frontend/src/features/auth/AuthContext.tsx).
- Componente controlado reutilizable (sin estado propio, todo por props): [StarRating.tsx](frontend/src/components/StarRating.tsx).
- Truco de `key` para remontar un componente: en [InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx), `<MediaPreview key={actual.id}>` reinicia el player al cambiar de item.

**Por qué.** Es el modelo estándar de React desde 2019; las clases quedaron obsoletas en la práctica.

---

## 22. Custom hooks

**Qué es.** Funciones `useAlgo()` que empaquetan lógica con hooks para reutilizarla y separar *lógica* de *renderizado*.

**Dónde.**
- [useInbox.ts](frontend/src/features/inbox/useInbox.ts): toda la mecánica de la cola de revisión (elemento actual, avanzar, saltar, quitar). `InboxPage` queda casi solo con JSX.
- [useCategories.ts](frontend/src/features/categories/useCategories.ts): carga + recarga de categorías, usado por 4 páginas distintas (DRY).
- [useLibrary.ts](frontend/src/features/library/useLibrary.ts): filtros que re-consultan la API al cambiar (patrón `useEffect` con dependencias).
- [useAuth](frontend/src/features/auth/AuthContext.tsx): acceso al contexto de sesión con validación.

**Cómo usarlos.** Si dos componentes repiten el mismo `useState`+`useEffect`, extrae un hook. Regla: los hooks solo se llaman en el nivel superior de componentes u otros hooks.

---

## 23. Context API (y por qué no Zustand)

**Qué es.** Mecanismo nativo de React para compartir estado con todo un subárbol sin pasar props nivel por nivel.

**Dónde.** [AuthContext.tsx](frontend/src/features/auth/AuthContext.tsx): `AuthProvider` envuelve la app en [main.tsx](frontend/src/main.tsx) y expone `{ email, isAuthenticated, login, register, logout }` vía `useAuth()`. La sesión inicial se restaura desde `localStorage` (el JWT es autocontenido).

**Por qué Context y no Zustand (decisión justificada).** El único estado global real de esta app es la sesión: cambia poquísimas veces (login/logout), así que el punto débil de Context (re-renders al cambiar el valor) es irrelevante. Todo lo demás (inbox, filtros, categorías) es estado *de su feature*, manejado con custom hooks locales. Zustand vale la pena cuando hay mucho estado compartido entre features lejanas que cambia con frecuencia — aquí solo agregaría una dependencia y un concepto más que aprender. **Regla aplicada: la herramienta más simple que cubra el requisito.**

---

## 24. axios e interceptores

**Qué es.** axios es el cliente HTTP; los **interceptores** son funciones que se ejecutan automáticamente antes de cada request o después de cada response.

**Dónde.** [lib/apiClient.ts](frontend/src/lib/apiClient.ts) — el servicio de API centralizado:
- Instancia única con `baseURL` (nadie escribe URLs completas).
- Interceptor de **request**: adjunta `Authorization: Bearer <token>` desde localStorage a *todas* las llamadas — ningún componente sabe de tokens.
- Interceptor de **response**: un 401 (token vencido) limpia la sesión y redirige a /login, en un solo lugar.
- Helper `mediaUrl(id)`: URL de streaming con el token por query (las etiquetas media no mandan headers).
- Helper `errorMessage`: extrae el `{ error }` que emite nuestro middleware de excepciones — el círculo se cierra: backend y frontend comparten el formato de error.

**Por qué.** Transversalidad: autenticación y manejo de sesión vencida resueltos una vez para las ~15 llamadas de la app.

---

## 25. react-router-dom y rutas protegidas

**Qué es.** La librería estándar de enrutamiento para SPAs de React: URLs ↔ componentes sin recargar la página.

**Por qué se eligió (decisión consultada).** La spec pide "rutas protegidas" y navegación entre 5 páginas; implementar un router a mano es reinventar una rueda compleja (history API, anidamiento, params). react-router-dom es el estándar de facto con años de mantenimiento.

**Dónde y cómo se usa.**
- Definición de rutas: [App.tsx](frontend/src/App.tsx) — `<Routes>/<Route>`, con rutas **anidadas**.
- Rutas protegidas: [ProtectedRoute.tsx](frontend/src/features/auth/ProtectedRoute.tsx) — si no hay sesión, `<Navigate to="/login">`; si la hay, `<Outlet/>` renderiza las hijas. Se declara **una vez** y protege las 5 páginas. (La seguridad real la da el backend con `[Authorize]`; esto es experiencia de usuario.)
- Layout compartido: [Layout.tsx](frontend/src/components/Layout.tsx) — la barra de navegación se renderiza una vez y `<Outlet/>` inserta la página activa; `<NavLink>` marca solo el enlace activo.
- Navegación programática: `useNavigate()` tras el login ([LoginPage.tsx](frontend/src/features/auth/LoginPage.tsx)).

---

## 26. TypeScript como contrato del frontend

**Qué es.** Tipos estáticos sobre JavaScript. Los tipos de [types.ts](frontend/src/types.ts) (`MediaItem`, `Category`) son el **espejo de los DTOs del backend**.

**Dónde.** Todo el frontend es `.ts/.tsx`. Los servicios tipan las respuestas (`apiClient.get<MediaItem[]>`), los componentes tipan sus props (interfaces en [StarRating.tsx](frontend/src/components/StarRating.tsx)), y los *union types* (`type: 'video' | 'image' | 'link' | 'file'`) hacen que un `switch` olvidado sea un error de compilación.

**Por qué.** Si el backend cambia un DTO, actualizas `types.ts` y el compilador señala **todos** los componentes afectados antes de ejecutar nada.

> ⚠️ **Pero el espejo no es automático (§41):** la serialización JSON liga **por nombre**. TypeScript comprueba que el frontend sea coherente con `types.ts`, no que `types.ts` lo sea con el backend. En v1.10 el contrato estaba mitad en español y nada se quejó.

---

## 27. Mantine — librería de componentes UI

**Qué es.** Mantine es una librería de **componentes de React** listos para usar (botones, inputs, selects, tarjetas, modales, notificaciones, rating de estrellas…) más un sistema de theming. A diferencia de Bootstrap (que es sobre todo CSS con clases), Mantine da **componentes de React tipados** que ya traen su comportamiento y accesibilidad.

**Dónde.**
- Configuración: [main.tsx](frontend/src/main.tsx) envuelve la app en `<MantineProvider theme={theme} defaultColorScheme="dark">` (modo oscuro nativo, por eso encaja con el diseño original); [theme.ts](frontend/src/theme.ts) centraliza color primario, radios y fuente; [postcss.config.cjs](frontend/postcss.config.cjs) habilita el preset de PostCSS que Mantine requiere.
- Uso en todas las pantallas: [LoginPage.tsx](frontend/src/features/auth/LoginPage.tsx) (`TextInput`, `PasswordInput`, `Paper`, `Alert`), [Layout.tsx](frontend/src/components/Layout.tsx) (`AppShell` con cabecera fija), [InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx) (`Grid`, `Card`, `Select`, `Badge`), [LibraryPage.tsx](frontend/src/features/library/LibraryPage.tsx) (filtros con `Select`, `ActionIcon`), [LinksPage.tsx](frontend/src/features/links/LinksPage.tsx) (`Textarea`, `FileButton`).
- El componente `Rating` de Mantine reemplazó las estrellas hechas a mano: [StarRating.tsx](frontend/src/components/StarRating.tsx) ahora es un envoltorio delgado que solo adapta la convención `null = sin calificar`.

**Por qué se eligió (decisión consultada).** Se pidió mejorar el aspecto visual. Frente a las alternativas evaluadas:
- **React-Bootstrap** (la opción que sonaba familiar): componentes clásicos, pero look más genérico y el modo oscuro pide más configuración.
- **Material UI**: muy completa pero más pesada y opinada.
- **Mantine** (elegida): trae modo oscuro de fábrica (encaja con el tema oscuro que ya teníamos), defaults muy pulidos y componentes específicos que esta app necesita (`Select`, `Rating`, `FileButton`, `Notifications`). Mejor relación resultado/esfuerzo para una app tipo panel.

**Cómo se aplicó sin romper la lógica.** El cambio fue **solo de presentación**: toda la lógica (custom hooks `useInbox`/`useLibrary`/`useCategories`, servicios, `AuthContext`, interceptores) quedó intacta. Se sustituyó el marcado JSX y se borró casi todo el CSS manual (`index.css` quedó mínimo; el estilado vive ahora en el tema y en los componentes). Encapsular `StarRating` fue clave: como el inbox, los links y la biblioteca lo usaban a través de su interfaz de props, cambiar su interior a Mantine no tocó ninguna de esas páginas.

**Cómo usarla.** Un componente nuevo se arma componiendo piezas de `@mantine/core` (`import { Button, Card, Stack } from '@mantine/core'`). Para cambiar el look global (ej. otro color primario), se edita `theme.ts`, no cada componente.

---

## 28. Relación muchos-a-muchos en EF Core (etiquetas)

*Agregado en v1.1 por el PRD "Formato híbrido de descripción". Por qué cambió: un item puede tener varias etiquetas y una etiqueta pertenece a varios items — la relación 1:N de categorías no alcanza para modelar eso.*

**Qué es.** Una relación N:M se materializa en SQL con una **tabla de unión**: `ItemTags` guarda pares (ItemId, TagId) con **clave primaria compuesta** para que el mismo par no se repita.

**Dónde.** Entidades [Tag.cs](backend/MediaOrganizer.Domain/Entities/Tag.cs) e [ItemTag.cs](backend/MediaOrganizer.Domain/Entities/ItemTag.cs); configuración con `HasKey(ie => new { ie.ItemId, ie.TagId })` y borrado en cascada en [AppDbContext.cs](backend/MediaOrganizer.Infrastructure/Persistence/AppDbContext.cs); consultas con `Include(...).ThenInclude(...)` (carga de dos niveles: item → unión → etiqueta) y filtros `Any()` que EF traduce a `EXISTS` en [MediaItemRepository.cs](backend/MediaOrganizer.Infrastructure/Persistence/Repositories/MediaItemRepository.cs).

**Por qué entidad de unión explícita** (EF también soporta N:M implícita): ver la tabla "a la cara" hace más claro el modelo para estudiar, y deja sitio para agregarle columnas después. La sincronización texto→etiquetas (el texto es la fuente de verdad, RF-F06) vive en [TagService.cs](backend/MediaOrganizer.Application/Services/TagService.cs): compara los hashtags del texto con las asociaciones existentes y agrega/quita solo la diferencia.

---

## 29. Normalización Unicode y columnas sombra

*Agregado en v1.1 por el PRD de búsqueda (RF-B02: buscar "saltenas" debe encontrar "salteñas"). Por qué cambió: SQLite no sabe quitar acentos en SQL, así que la comparación no podía hacerse en la consulta.*

**Qué es.** La **descomposición Unicode NFD** separa cada letra acentuada en letra base + marca diacrítica ("ñ" → "n" + "~"); descartando las marcas queda el texto "plano". Como SQLite no puede hacerlo en SQL, guardamos **columnas sombra** ya normalizadas (`NormalizedName`, `NormalizedDescription`) y buscamos sobre ellas con `LIKE` — la solución exacta que propone el PRD §6.

**Dónde.**
- El normalizador puro: [TextNormalizer.cs](backend/MediaOrganizer.Domain/Common/TextNormalizer.cs) (en Domain: lógica sin dependencias que usan varias capas).
- El truco clave: [AppDbContext.cs](backend/MediaOrganizer.Infrastructure/Persistence/AppDbContext.cs) **sobrescribe `SaveChangesAsync`** y recalcula las columnas sombra de todo item agregado/modificado. Centralizado ahí, es *imposible* que un servicio olvide actualizarlas.
- El mismo algoritmo en el frontend para el resaltado accent-insensible: [HighlightedText.tsx](frontend/src/features/library/HighlightedText.tsx) (se normaliza carácter a carácter y se marcan los índices en el texto original).
- El parseo de la sintaxis de búsqueda (`#etiqueta` vs términos, AND implícito): [LibraryService.cs](backend/MediaOrganizer.Application/Services/LibraryService.cs).

**Mejora futura documentada en el PRD:** migrar a SQLite FTS5 si el volumen crece; como el parseo vive en el backend, ese cambio sería interno (el endpoint no cambia).

---

## 30. Web Speech API (dictado por voz)

*Agregado en v1.1. Contexto: los PRDs de formato y búsqueda dependían de un PRD base de dictado que no estaba implementado; se decidió (pregunta de alcance consultada) implementar campo + dictado juntos usando la API nativa del navegador.*

**Qué es.** API de reconocimiento de voz **incluida en el navegador** (`SpeechRecognition`/`webkitSpeechRecognition` en Chrome y Edge): se configura idioma (`es-ES`), se reciben transcripciones por eventos y no requiere **ninguna librería ni clave de API**.

**Dónde.** [DescriptionInput.tsx](frontend/src/components/DescriptionInput.tsx): botón 🎤, acumulación de resultados finales, y el **post-procesado del PRD** (RF-F04): la regex `/(hashtag|etiqueta)\s+(palabra)/` convierte lo dictado *"...hashtag receta"* en `#receta`. Se aceptan ambas palabras disparadoras (decisión sobre la pregunta abierta 1 del PRD: soportar las dos no cuesta nada).

> 🔤 Esas dos palabras disparadoras siguen **en español** incluso tras v1.10: son lo que el usuario *pronuncia*, no código.

**Limitación honesta (documentada también en la GUIA-TECNICA):** en Chrome el audio se procesa en servidores de Google → el dictado **requiere internet**. Es la única excepción al principio local-first del proyecto; se aceptó porque la alternativa (modelo de voz local) exigiría dependencias enormes. Si no hay soporte (Firefox), el botón queda deshabilitado con aviso — *degradación elegante*.

**Bonus del mismo componente:** el **resaltado en vivo de hashtags** (RF-F01) usa la técnica del *backdrop*: un `div` detrás del `textarea` renderiza el mismo texto con los `#tags` coloreados, y el `textarea` encima tiene el texto transparente (solo se ve su cursor). Requiere fuente y padding **idénticos** en ambos — por eso comparten un objeto de estilos.

---

## 31. Debounce, multipart/form-data y object URLs

*Agregados en v1.1: tres técnicas puntuales que sostienen la búsqueda en vivo y la conversión link→video.*

**Debounce (RF-B06).** Buscar "mientras se escribe" sin bombardear la API: se espera a que el usuario deje de teclear ~250 ms antes de consultar. En [LibraryPage.tsx](frontend/src/features/library/LibraryPage.tsx) con `useDebouncedValue` de `@mantine/hooks` (ya lo teníamos instalado — cero dependencias nuevas): el input actualiza estado local al instante (la UI se siente viva) y solo el valor "asentado" dispara la petición.

**multipart/form-data (RF-L04).** El único formato HTTP que permite enviar un **archivo binario junto con campos de texto** en una sola petición. Frontend: `FormData` en [itemsApi.ts](frontend/src/lib/itemsApi.ts) (axios arma el multipart solo). Backend: `IFormFile` + `[FromForm]` en [ItemsController.cs](backend/MediaOrganizer.API/Controllers/ItemsController.cs), con `[RequestSizeLimit]` elevado a 2 GB (el tope por defecto de ASP.NET, ~28 MB, es demasiado chico para videos). El controlador pasa el archivo a Application **como `Stream`** — Application no conoce `IFormFile`, que es un tipo de ASP.NET: las capas siguen limpias.

**Object URLs (RF-L03).** `URL.createObjectURL(file)` crea una URL local hacia un archivo elegido por el usuario **sin subirlo**: así la previsualización del video adjunto es instantánea y, si el usuario cancela o pulsa "Quitar video", *nunca se transfirió ni escribió nada* — la atomicidad del caso borde del PRD sale gratis del diseño. La URL se libera con `revokeObjectURL` al desmontar (evita fugas de memoria). En [InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx) y [LinksPage.tsx](frontend/src/features/links/LinksPage.tsx).

**La atomicidad del lado del servidor** repite el patrón del PRD principal 8.4: primero el disco (escribir el archivo con la regla anti-colisión compartida en [FileSystemService.cs](backend/MediaOrganizer.Infrastructure/Services/FileSystemService.cs)), después la BD; si la BD falla se borra la copia recién escrita ([MediaItemService.ConvertLinkToVideoAsync](backend/MediaOrganizer.Application/Services/MediaItemService.cs)).

---

## 32. Normalización de URLs, restricción UNIQUE y backfill de datos

*Agregado en v1.2 por el PRD "Links duplicados". Por qué cambió: el mismo link llegaba con distinto tracking (`?utm_source=...`), mayúsculas o forma corta (`youtu.be`), y el sistema los trataba como distintos.*

**Qué es.** Tres piezas que trabajan juntas:
1. **Normalización canónica** ([UrlNormalizer.cs](backend/MediaOrganizer.Domain/Common/UrlNormalizer.cs)): convierte cada URL a una forma única — minúsculas, sin `www./m.`, sin barra final, sin parámetros de tracking (los de contenido como `?v=` se conservan), `youtu.be/X` → `youtube.com/watch?v=X`, y los parámetros restantes ordenados alfabéticamente (para que `?a=1&b=2` = `?b=2&a=1`). Usa la clase `Uri` de .NET para descomponer la URL en partes en vez de manipular strings a mano.
2. **Restricción UNIQUE en BD** (RF-DUP04, [AppDbContext.cs](backend/MediaOrganizer.Infrastructure/Persistence/AppDbContext.cs)): la columna `NormalizedUrl` tiene índice único — la "red de seguridad": aunque toda la lógica fallara, el INSERT de un duplicado es rechazado por SQLite. Detalle de SQLite: un índice UNIQUE admite múltiples NULL, así los archivos (que no tienen URL) no chocan entre sí.
3. **Backfill de migración** ([LinkService.BackfillNormalizedUrlsAsync](backend/MediaOrganizer.Application/Services/LinkService.cs), invocado al arrancar en [Program.cs](backend/MediaOrganizer.API/Program.cs)): los links creados ANTES del feature no tienen el campo; al primer arranque se calcula para todos. **El caso interesante:** si dos links legados son duplicados entre sí, solo el más antiguo puede recibir el valor (el índice único no admite dos); el resto queda NULL y se resuelve con el botón "Eliminar duplicados", que detecta grupos calculando la normalización **al vuelo** (no confía solo en la columna). Es idempotente: en arranques siguientes no hay nada pendiente y no hace nada.

**Decisión de diseño anotada:** a diferencia de las columnas sombra de búsqueda (§29, mantenidas automáticamente en `SaveChangesAsync`), `NormalizedUrl` se asigna **explícitamente** solo al crear el link. Motivo: si el override la recalculara siempre, un update cualquiera (ej. cambiar estrellas) sobre un duplicado legado con campo NULL intentaría asignarle un valor ya ocupado y explotaría la restricción UNIQUE en una operación que no tiene nada que ver. Lección: los datos derivados automáticos son cómodos, pero cuando llevan restricción de unicidad conviene controlarlos a mano.

**Dónde más.** La deduplicación al ingresar (lote + sistema, con desglose para el resumen) está en [LinkService.AddLinksAsync](backend/MediaOrganizer.Application/Services/LinkService.cs); la limpieza con traslado de datos parciales (RF-DUP07), en `RemoveDuplicatesAsync` del mismo archivo.

---

## 33. Procesos externos: yt-dlp desde .NET

*Agregado en v1.2 por el PRD "Descarga directa". Por qué: descargar video de cientos de plataformas es un problema gigante ya resuelto por yt-dlp (open source, estándar de facto); reimplementarlo sería absurdo.*

**Qué es.** `System.Diagnostics.Process` permite lanzar **otro programa** desde .NET, pasarle argumentos y leer sus salidas. [YtDlpDownloader.cs](backend/MediaOrganizer.Infrastructure/Services/YtDlpDownloader.cs) lanza `yt-dlp.exe` y:
- lee su **stdout en vivo** (evento `OutputDataReceived`) parseando el progreso con una regex sobre líneas `[download]  43.2% ...` (el flag `--newline` es clave: sin él, yt-dlp sobreescribe la misma línea y no hay nada que parsear);
- acumula su **stderr** y al terminar lo clasifica en tipos de error ([tabla del PRD 6.2](docs/prd/PRD-feature-descarga-directa.md)): "Unsupported URL" → *no es video*, "Private video" → *privado/eliminado*, "DRM" → *no permitido*, etc. Cada tipo tiene su mensaje de usuario en lenguaje simple;
- se **cancela** matando el árbol de procesos (`process.Kill(entireProcessTree: true)`) registrado sobre el `CancellationToken` — así el botón Cancelar del frontend termina el yt-dlp real.

**El contrato limpio:** Application define [IVideoDownloader](backend/MediaOrganizer.Application/Interfaces/IVideoDownloader.cs) — nótese que **no lanza excepciones por fallos de descarga**: devuelve un `DownloadResult` tipificado, porque el PRD trata el fallo como *estado de primera clase* (algunas plataformas simplemente no permiten descargar). Infrastructure implementa; si mañana cambia el motor, el contrato queda.

**Dónde viven los ejecutables (decisión consultada):** en `tools/` **dentro del proyecto**, no instalados en el sistema — reversible, autocontenido y sin tocar el PATH. La app verifica su presencia al arrancar y expone `GET /api/downloads/engine` para que la UI deshabilite el botón con el motivo si faltan.

---

## 34. Singleton con estado y polling (descargas en segundo plano)

*Agregado en v1.2. Por qué: una descarga tarda minutos; no puede vivir dentro de una petición HTTP (timeout, sin progreso visible).*

**Qué es.** El patrón **iniciar + polling**: `POST /api/downloads` arranca la tarea y responde al instante (**202 Accepted**); el frontend consulta `GET /api/downloads/current` cada 600 ms para pintar el progreso; `POST /api/downloads/cancel` la aborta.

**Dónde.** [DownloadService.cs](backend/MediaOrganizer.Application/Services/DownloadService.cs), registrado como **singleton** a propósito — el PRD fija "una descarga a la vez" (4.5), así que UNA instancia para toda la app guarda el estado (`downloading → saving → success | error`), protegido con `lock` porque lo tocan varios hilos. El frontend consume todo con el hook [useVideoDownload.ts](frontend/src/lib/useVideoDownload.ts), compartido por inbox y links (misma regla DRY que `useCategories`): el intervalo de polling **solo existe mientras hay descarga activa**.

**Dos técnicas dentro que valen estudio:**
- **Singleton + Scoped no se mezclan directo:** el DbContext es Scoped (uno por request), pero este singleton vive para siempre. Para tocar la BD desde la tarea en segundo plano crea un **scope propio** con `IServiceScopeFactory` y saca de él un `IMediaItemService` fresco. Regla de .NET: un singleton jamás captura servicios scoped en el constructor (el contenedor de hecho lo prohíbe).
- **Watchdog de inactividad** (PRD 4.5): una tarea paralela vigila la marca de tiempo del último progreso; si pasan 60 s sin avance, cancela la descarga y la reporta como fallo de red — así un yt-dlp colgado no deja la app "descargando…" para siempre.

**Garantía RF-D08 (nada a medias):** cada descarga usa una subcarpeta temporal propia (`descargas_tmp/<guid>/`) que se borra al terminar, cancelar o fallar; los huérfanos de un cierre abrupto se limpian al arrancar la app. El archivo solo se **mueve** a la carpeta de la categoría después de descargado completo, reutilizando la conversión link→video de la v1.1 ([MediaItemService.ConvertLinkFromLocalFileAsync](backend/MediaOrganizer.Application/Services/MediaItemService.cs)).

---

## 35. Extracción de metadatos, tokens enlazados y lote con throttle

*Agregado en v1.3 por el PRD "Fecha de publicación". Por qué: la fecha de publicación no está en la URL — vive en la plataforma y hay que consultarla por red.*

**Qué es.** Tres técnicas que sostienen el feature:

1. **Extracción de metadatos sin descargar** ([MetadataExtractor.cs](backend/MediaOrganizer.Infrastructure/Services/MetadataExtractor.cs)): reutiliza el mismo yt-dlp de la v1.2 pero con `--dump-single-json --skip-download` — devuelve un JSON con `upload_date`/`timestamp` **sin bajar el video**. Se parsea con `System.Text.Json`. Como respaldo para links que no son video, un `HttpClient` trae el HTML y una regex lee las meta-tags Open Graph (`article:published_time`, `datePublished`). Todo detrás del puerto [IMetadataExtractor](backend/MediaOrganizer.Application/Interfaces/IMetadataExtractor.cs), que —igual que el descargador— **no lanza por fallos**: devuelve `Fetched / WithoutDate / Failed`. La distinción importa: "sin fecha" es definitivo (se marca consultado, no se reintenta), "fallo" es transitorio (reintentable). Eso evita reintentar a ciegas (RF-FP07).

2. **`HttpClient` estático reutilizado:** crear un `HttpClient` por consulta agota los sockets del sistema (bug clásico de .NET). Se usa **una instancia estática** compartida, con un `User-Agent` para que los sitios no rechacen la petición.

3. **Tokens de cancelación ENLAZADOS** ([MediaItemService.GetPublishedAtAsync](backend/MediaOrganizer.Application/Services/MediaItemService.cs)): cada consulta necesita DOS motivos para cancelarse — su propio timeout (30 s) **y** que el lote la cancele. `CancellationTokenSource.CreateLinkedTokenSource(ct)` + `CancelAfter(...)` combina ambos: el token resultante se dispara con el que ocurra primero. Y en el extractor, ese token está **registrado para matar el proceso yt-dlp** (`ct.Register(() => process.Kill(entireProcessTree: true))`), así una cancelación no deja un yt-dlp huérfano (bug que detecté probando y corregí).

**El lote** ([DatesUpdateService.cs](backend/MediaOrganizer.Application/Services/DatesUpdateService.cs)) es el mismo patrón singleton + polling de la descarga (§34), pero en vez de una operación itera N links con un **`Task.Delay` de throttle entre cada uno** (RF-FP06): consultar 2000 links de golpe haría que las plataformas te bloqueen. Un detalle fino del bucle: la `OperationCanceledException` **no** se traga como "link fallido" — se deja propagar para que el lote termine limpio como "cancelado", mientras que cualquier *otro* error de un link sí se cuenta como fallido sin tumbar todo el proceso.

**Decisión de alcance:** en v1 solo se guarda la fecha, aunque el JSON de yt-dlp también trae título y autor. Guardarlos (y usar el título real en vez de la URL cruda) es un candidato inmediato a v2 — el costo de red ya está pagado en la misma llamada.

---

## 36. Recorrido recursivo, limpieza de árboles y la papelera de la app

*Agregado en v1.4 por el PRD "Inbox recursivo y papelera propia". Por qué cambió: los archivos anidados en subcarpetas eran invisibles (el escaneo era de un solo nivel), y el usuario prefería una cola de descarte propia en vez de la Papelera de Windows.*

**Recorrido recursivo (RF-REC01).** Un solo cambio de parámetro lo habilita: `Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)` en [FileSystemService.cs](backend/MediaOrganizer.Infrastructure/Services/FileSystemService.cs) — de "solo primer nivel" a "todo el árbol". Sigue siendo *lazy* (no carga todo en memoria), y como la sincronización disco↔BD siempre comparó **rutas completas**, el resto del sistema no necesitó cambios. Lección: cuando el diseño usa identificadores completos desde el día uno, extender el alcance sale casi gratis.

**La consecuencia que sí requirió diseño — exclusiones (RF-REC05):** con recursividad, si la carpeta organizada estuviera dentro del inbox, la app *re-escanearía lo ya clasificado*. Dos defensas: [InboxService](backend/MediaOrganizer.Application/Services/InboxService.cs) filtra todo lo que esté bajo el organizado o la papelera, y [SettingsService](backend/MediaOrganizer.Application/Services/SettingsService.cs) directamente rechaza configurar el organizado dentro del inbox (validar la configuración imposible es mejor que manejarla).

**Limpieza de carpetas vacías (RF-REC03/REC04).** `CleanEmptyFolders(folder, root)` sube por el árbol borrando carpetas vacías con TRES seguros: (1) verifica `EnumerateFileSystemEntries().Any()` antes de borrar; (2) `Directory.Delete(recursive: false)` **lanza** si la carpeta tiene contenido — doble seguro contra condiciones de carrera; (3) la comparación de rutas con la raíz corta el ascenso antes de tocar el inbox mismo. Detalle de orden: la limpieza corre **después** de confirmar la BD ([MediaItemService](backend/MediaOrganizer.Application/Services/MediaItemService.cs)) — si corriera antes y la BD fallara, el rollback (mover el archivo de vuelta) no tendría carpeta a dónde volver. Y es *cosmética*: va en un try/catch que nunca rompe la operación principal.

**Papelera propia (RF-DEL01).** "Eliminar" dejó de ser `SendToRecycleBin` y pasó a ser el mismo `MoveFile` de siempre hacia la carpeta "Para eliminar" — **reutilización**: hereda gratis la regla anti-colisión "nunca sobrescribir". La ruta efectiva se calcula en UN lugar (`EffectiveToDeletePath`: la configurada o el default `{organizado}\_Para eliminar`), y [TrashService](backend/MediaOrganizer.Application/Services/TrashService.cs) es un servicio chico y enfocado (SRP): info, abrir en Explorador, y "Vaciar" — que usa el viejo `SendToRecycleBin` como red de seguridad (Papelera de Windows = recuperable). El principio del PRD original se conserva: **la app jamás borra permanentemente**; ahora además el usuario controla el *cuándo*.

---

## 37. Conexión dinámica por petición y estado de aplicación vs. de negocio

*Agregado en v1.5 por el PRD "Espacios de trabajo". Por qué cambió: el usuario quería varias bibliotecas independientes (otros videos, otra data) eligiendo cuál usar desde la propia app, sin reiniciar.*

**Qué es (conexión dinámica).** Hasta la v1.4, la cadena de conexión se fijaba UNA vez al arrancar (`AddDbContext(options => UseSqlite(fixedConnectionString))`). La v1.5 usa la sobrecarga que recibe el `IServiceProvider`: **cada petición** resuelve la conexión preguntándole al registro de espacios ([DependencyInjection.cs](backend/MediaOrganizer.Infrastructure/DependencyInjection.cs)). Como el `DbContext` es Scoped (uno por request), activar otro espacio hace que las peticiones siguientes abran la BD nueva — **cambio de biblioteca en caliente**. Activar = actualizar el registro + `Migrate()` + backfills idempotentes ([WorkspacesService.cs](backend/MediaOrganizer.Application/Services/WorkspacesService.cs)) — activar un espacio ES un "arranque" de esa biblioteca.

**Qué es (estado de aplicación vs. de negocio).** La lista de espacios **no puede vivir en la BD**: ¡es la que decide QUÉ BD usar! Vive en `espacios.json` junto a la app ([JsonWorkspaceRegistry.cs](backend/MediaOrganizer.Infrastructure/Services/JsonWorkspaceRegistry.cs)), detrás del puerto [IWorkspaceRegistry](backend/MediaOrganizer.Application/Interfaces/IWorkspaceRegistry.cs). Es la misma distinción que las herramientas de `tools/`: cosas DE la app, no DE una biblioteca. En el primer arranque el registro se siembra con "Personal" → la BD de `appsettings.json` (compatibilidad total: la cadena de conexión pasa a ser solo semilla).

**Tres detalles de seguridad/robustez que valen estudio:**
- **Tokens atados a su espacio:** ambas BDs suelen tener un usuario con id 1, así que un JWT de "Personal" autenticaría en "Trabajo". Se resolvió con un claim `workspace` en el token ([JwtTokenGenerator.cs](backend/MediaOrganizer.Infrastructure/Services/JwtTokenGenerator.cs)) validado contra el espacio activo en `OnTokenValidated` ([Program.cs](backend/MediaOrganizer.API/Program.cs)): token de otro espacio → 401 → login. Las sesiones no se cruzan.
- **Bloqueo por operaciones en curso (RF-E08):** una descarga en segundo plano abriría un scope DESPUÉS del cambio y escribiría en la BD equivocada; `WorkspacesService` rechaza el cambio si hay descarga o lote activos.
- **Pools de SQLite:** las conexiones pooleadas mantienen abiertos los `.db` de espacios anteriores (no podrías borrar el archivo de un espacio quitado). Al activar se llama `SqliteConnection.ClearAllPools()` ([DbMigrator.cs](backend/MediaOrganizer.Infrastructure/Services/DbMigrator.cs)). Este se encontró **probando**, no compilando: el `rm` del archivo de prueba falló con "Device or resource busy".

**El marcador de carpetas (RF-E09).** Un espacio no puede ver las BDs de los otros, así que la validación "esta carpeta ya la usa otro espacio" se hace con un archivo `.organizador-espacio` escrito dentro del inbox/organizado al guardar configuración ([SettingsService.cs](backend/MediaOrganizer.Application/Services/SettingsService.cs)): si el marcador nombra a otro espacio → 409 con el dueño y una sugerencia; el frontend ofrece "continuar de todos modos" reenviando con la confirmación puesta (dos requests, patrón advertir-confirmar). El escaneo del inbox excluye el marcador.

> ⚠️ **Lo que reveló v1.10 aquí (§41):** `espacios.json` se lee **por nombre de propiedad**. Renombrar las propiedades C# sin migrar el archivo habría hecho que el registro cayera al *seed* — **perdiendo el espacio "videos"**.

---

## 38. Re-renders en React: React.memo y ventana de renderizado

*Agregado en v1.6, a raíz de un problema real reportado por el usuario: escribir en la descripción del inbox iba lento. El mejor caso de estudio de rendimiento del proyecto.*

**El modelo mental que hay que tener.** En React, cuando cambia un estado (`useState`), **todo el componente que lo contiene se vuelve a ejecutar y re-renderizar, incluidos sus hijos**. Normalmente es barato y no se nota. Se vuelve caro cuando (a) el estado cambia con mucha frecuencia y (b) el componente contiene algo grande.

**El bug, paso a paso.** El texto de la descripción vive como estado de `InboxPage` (necesario: el botón Clasificar lo lee). Cada tecla → `setDescription` → re-render de TODA la página… que incluía la tira de navegación con **un botón por cada item del inbox**. Con 5 items de prueba: invisible. Con los ~2.000 reales del usuario: ~2.000 botones de Mantine redibujados **por tecla**. La lección: *los problemas de rendimiento de renderizado son proporcionales a los datos — hay que probar con volumen real* (misma lección que la memoria del proyecto: los bugs aparecen ejecutando, no compilando).

**Arreglo 1 — `React.memo`** ([InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx), componente `InboxStrip`): envuelve un componente para que **solo** se re-renderice si sus props cambian (comparación superficial). La tira recibe `items`, `index` y `goTo`; mientras escribes, ninguna cambia → React salta la tira completa. **Requisito sutil:** `goTo` debe tener identidad estable entre renders — y la tiene porque `useInbox` la crea con `useCallback` (§21). Sin ese `useCallback`, el memo no serviría de nada: la prop "cambiaría" en cada render. Así se conectan las piezas: `useCallback` no era decorativo, era la condición para poder memoizar después.

**Arreglo 2 — ventana de renderizado:** aun sin escribir, montar 2.000 botones es DOM inútil (nadie scrollea 2.000 chips). La tira ahora dibuja ~25 alrededor del elemento actual, con extremos "… +N" que saltan de a 25. Es la versión simple de lo que las librerías llaman *virtualización* (react-window, etc.) — para una tira de navegación, la ventana fija basta y no agrega dependencias.

**Medición (con el inbox real de 2.027 items):** botones en el DOM: ~2.040 → **22**; tecleo simulado de 61 teclas: **12,3 ms por tecla** — bajo los ~16 ms de un cuadro a 60 fps, o sea escritura fluida.

**Cuándo aplicar esto (regla práctica):** si escribir en un input se siente lento, casi nunca es el input — busca qué componente contiene ese estado y qué cosa GRANDE está re-renderizando de rebote. Las salidas típicas, de más simple a más compleja: memoizar lo grande (`React.memo` + props estables), bajar el estado a un componente más chico, o virtualizar la lista.

---

## 39. Handles y FileShare en Windows: mover un archivo que se está leyendo

*Agregado en v1.7, a raíz de un bug real reportado por el usuario: clasificar un video mientras se reproducía fallaba con "archivo en uso". El culpable resultó ser la propia app.*

**El modelo mental.** Cuando un programa abre un archivo en Windows obtiene un **handle**, y al abrirlo declara con `FileShare` qué les permite hacer a los DEMÁS mientras él lo tiene abierto: `Read` (leerlo), `Write` (escribirlo), `Delete` (borrarlo **o renombrarlo/moverlo** — mover es un renombrado). Si alguien intenta una operación no compartida por algún handle abierto, Windows la rechaza con "el archivo está en uso".

**El bug, paso a paso.** Para reproducir un video, [MediaController.cs](backend/MediaOrganizer.API/Controllers/MediaController.cs) se lo transmite al navegador — o sea, el backend tiene un handle de lectura abierto todo el tiempo que dura la reproducción (y el buffer). Ese handle lo abría `PhysicalFile(...)` de ASP.NET con `FileShare.ReadWrite`… **sin `Delete`**. Entonces el `File.Move` de la clasificación — ejecutado por el mismo backend, un par de segundos después — chocaba contra el handle del streaming: **auto-bloqueo**. El detector de "archivo en uso" del PRD 8.4 funcionó perfecto; solo que el "otro programa" éramos nosotros.

**El fix.** Abrir el stream nosotros mismos declarando el compartido completo:

```csharp
new FileStream(path, FileMode.Open, FileAccess.Read,
    FileShare.ReadWrite | FileShare.Delete,   // ← la clave es Delete
    bufferSize: 64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
```

y servirlo con `File(stream, contentType, enableRangeProcessing: true)` — que conserva los range requests (§18) igual que `PhysicalFile`; lo único que cambió es **cómo se abre** el archivo.

**El detalle elegante (verificado en vivo):** al mover el archivo con el stream abierto, la reproducción **no se corta** — en Windows el handle apunta al archivo, no a su ruta, así que "sigue" al archivo renombrado. En la prueba: se clasificó un video con un stream lento a mitad de descarga → 200, el archivo apareció en su categoría, y el stream terminó de leer sin error.

**Tres lecciones:**
1. "Archivo en uso" no siempre es otro programa: **búscate primero a ti mismo** (¿quién más en MI proceso tiene un handle sobre esto?).
2. Los helpers de framework (`PhysicalFile`) traen defaults razonables pero no siempre los que tu caso necesita; saber qué hacen por dentro (qué `FileShare` usan) es lo que permite diagnosticar.
3. El mensaje de error del PRD 8.4 sigue teniendo sentido: ahora solo salta con bloqueos **externos** reales (el video abierto en VLC, por ejemplo) — que es lo que siempre debió cubrir.

---

## 40. Preferencias de UI en localStorage y estado derivado con useMemo

*Agregado en v1.8 (PRD categorías-iconos + clasificación rápida). Buen ejemplo de dónde vive cada tipo de estado y cómo se derivan valores sin re-consultar.*

**Dónde vive cada dato (la decisión de fondo).** El feature agregó tres "estados" nuevos y cada uno fue a su lugar natural:
- El **emoji de la categoría** es dato de negocio → **BD** (columna `Icon`, [Category.cs](backend/MediaOrganizer.Domain/Entities/Category.cs)); viaja en el DTO como cualquier otro campo.
- El **toggle "clasificación rápida"** y el **orden de los botones** son preferencias de *interfaz*, no de negocio → **localStorage** ([InboxPage.tsx](frontend/src/features/inbox/InboxPage.tsx)). No tiene sentido migrarlos a la BD ni sincronizarlos entre espacios: son de "este navegador, este usuario". Misma distinción que en §37 (estado de app vs. de negocio), ahora del lado del frontend.

**Persistir en localStorage con hooks.** El patrón: leer el valor inicial en el *initializer* de `useState` (una función, para leerlo solo una vez) y escribirlo con un `useEffect` que depende de ese estado:
```tsx
const [quick, setQuick] = useState(() => localStorage.getItem('classify_quick') === '1');
useEffect(() => { localStorage.setItem('classify_quick', quick ? '1' : '0'); }, [quick]);
```

**Estado derivado, no duplicado.** El orden de los botones NO se guarda como una segunda lista en el estado (eso obligaría a re-sincronizarla cada vez que cambian las categorías o el criterio). Se **deriva** con `useMemo` de las dos fuentes de verdad (las categorías y el criterio de orden):
```tsx
const sortedCategories = useMemo(() => {
  const copy = [...categories];
  copy.sort(order === 'mostused' ? ... : (a, b) => a.name.localeCompare(b.name));
  return copy;
}, [categories, order]);
```
`useMemo` recalcula solo cuando cambia una dependencia; entre renders idénticos devuelve la misma lista (evita reordenar en cada tecleo). Regla general: **si un valor se puede calcular de otros que ya tienes, derívalo — no lo guardes en un estado paralelo** (una copia que se desincroniza es una fuente de bugs).

**La lógica del modo rápido, en una línea legible.** `const quickActive = quick && isVideo;` concentra la regla del PRD (el modo solo aplica a videos, RF-IC05/06) en un solo valor derivado que gobierna todo: si el toggle se puede editar, si el clic en la categoría clasifica o solo selecciona, y si se muestra el botón grande de Clasificar. Un concepto del dominio → un nombre → usado en varios lugares, en vez de repetir `quick && current?.type === 'video'` esparcido.

---

## 41. Renombrar un sistema vivo: migraciones de datos y el idioma como capa

**Qué es.** v1.10 renombró el sistema entero de español a inglés — código, esquema
de BD y contrato HTTP — con **15.151 items reales** dentro y sin perder ninguno.
No es un concepto de librería, sino una técnica: cómo se cambia algo transversal
en un sistema que ya tiene datos y usuarios.

**Por qué importa.** Es el tipo de cambio que parece mecánico (*"buscar y
reemplazar"*) y no lo es, porque toca cuatro capas que se sincronizan solas
**solo si tú las sincronizas**: el código, la base, el contrato con el frontend y
los datos ya guardados.

### 41.1 Una migración de esquema que EF no puede escribir

El scaffolding de EF compara el modelo nuevo contra el snapshot anterior. Ante un
renombrado ve *"desapareció la tabla `Categorias`, apareció `Categories`"* y
genera `DropTable` + `CreateTable`. **Eso borra los datos.**

La solución es escribir el cuerpo a mano con las operaciones que sí preservan
datos, conservando lo autogenerado que sirve (el `.Designer.cs` y el snapshot):

```csharp
migrationBuilder.RenameTable(name: "Categorias", newName: "Categories");
migrationBuilder.RenameColumn(name: "Tipo", table: "Items", newName: "Type");
```

**Detalle no obvio:** la tabla de `MediaItem` se llama `Items`, no `MediaItems`.
EF toma el nombre del **`DbSet`**, no del tipo.

Ver [la migración](backend/MediaOrganizer.Infrastructure/Migrations/20260716181758_RenombradoEsquemaIngles.cs).

### 41.2 El esquema no es lo único que hay que migrar: los DATOS también

Aquí está la trampa. Los enums se persisten con `HasConversion<string>()`, así que
lo guardado no es un número: es **el nombre del miembro del enum**.

```csharp
e.Property(i => i.Type).HasConversion<string>();  // guarda "Imagen", no 2
```

Renombrar `ItemType.Imagen` → `ItemType.Image` cambia el código, pero las
15.151 filas siguen diciendo `'Imagen'` — y EF lanza excepción al materializarlas.
La migración debe llevar **SQL de datos** además del de esquema:

```csharp
migrationBuilder.Sql("UPDATE Items SET Type = 'Image' WHERE Type = 'Imagen';");
```

> **El `;` no es decorativo.** EF añade el terminador a las operaciones que genera
> él, pero inserta el texto de `Sql(...)` **verbatim**. Sin `;`, `dotnet ef
> migrations script` produce SQL inválido. Con `database update` no se nota
> (cada comando va suelto), así que el fallo aparece justo cuando ibas a desplegar.

**Lección general:** una conversión de valor (`HasConversion`, JSON serializado,
enums como texto) convierte cualquier renombrado del código en una **migración de
datos**. Si algo se guarda como texto derivado de un nombre, ese nombre es parte
del esquema aunque no lo parezca.

### 41.3 El idioma es una capa con su propia frontera

La convención adoptada — **código en inglés, comentarios y UI en español** — obliga
a decidir, para cada cadena, de qué lado está. Y las herramientas no saben hacerlo:

Un `sed 's/\bestado\b/status/g'` no distingue una variable de un texto de botón.
Resultado real de v1.10: `"Cola de pending"`, `"📅 Actualizar dates"`,
`"Convertir en video y classify"` — **todo compilaba y `tsc` pasaba limpio**,
porque nadie revisa el contenido de los strings.

**Qué funcionó** (ver también [COMANDOS §14.7](COMANDOS.md#147-el-bug-que-ningún-compilador-vio)):
1. Renombrar **solo identificadores compuestos** con `sed` (`_estadoDescarga`,
   `LimpiarOrigenSiQuedoVacio`): no aparecen en prosa española.
2. Los términos ambiguos (`estado`, `nombre`, `ruta`), a mano.
3. Tras cada reemplazo, revisar el diff **filtrando solo comentarios y cadenas**.
4. Al final, un barrido que busque **palabras inglesas dentro de texto español**
   — que es exactamente lo que un compilador nunca verá.

### 41.4 Inventariar lo que no sospechas

El inventario inicial buscaba una lista de palabras (`categoria`, `nombre`,
`ruta`…) y **se saltó un archivo entero**: `Pbkdf2PasswordHasher.cs`, con
`Iteraciones`, `TamanoSal`, `sal`, `partes`, `hashEsperado`. Ninguna de esas
palabras estaba en la lista.

**Lección:** para responder *"¿queda algo?"*, extraer **todos** los identificadores
y filtrar después. Buscar lo que esperas encontrar solo confirma tus sospechas.

> Nota sobre datos derivados: el hash de contraseña se guarda como
> `{iteraciones}.{sal}.{hash}` — lo almacenado es el **valor** `100000`, no el
> nombre de la constante. Por eso renombrar `Iteraciones` → `Iterations` **no**
> invalida las contraseñas. Saber qué se guarda (valor vs. nombre) es la
> diferencia entre un renombrado seguro y una migración de datos.

---

## 42. Previsualizar sin abrir: decorador, política pura y honestidad del dato

**Qué feature es.** v1.11: al mostrarse un link en el inbox, la app consulta
sola qué hay del otro lado — miniatura, título, duración, canal — y si el
contenido sigue vivo. El usuario deja de abrir links para descubrir que están
muertos.

### 42.1 El patrón DECORADOR (y por qué el caché no va dentro del servicio)

**Qué es.** Una clase que **implementa la misma interfaz** que otra y a la vez
**la envuelve**, añadiendo comportamiento sin modificarla.

**Dónde.** [CachedLinkPreviewFetcher.cs](backend/MediaOrganizer.Infrastructure/Services/CachedLinkPreviewFetcher.cs)
implementa `ILinkPreviewFetcher` y recibe otro `ILinkPreviewFetcher` en el
constructor. Quien pide la interfaz recibe el caché; el caché consulta su
diccionario y, si no hay nada, delega en el de verdad.

**Por qué así y no un `if` dentro de `LinkPreviewFetcher`.** Son dos
responsabilidades que cambian por motivos distintos: *cómo se consulta un
sitio* y *cuánto vale recordar la respuesta*. Separadas, `LinkPreviewFetcher`
no tiene una sola línea de caché, y quitar el caché es borrar una línea del
registro de DI. Es la "O" de SOLID en su forma más concreta: se extendió el
comportamiento sin modificar la clase existente.

**El registro, a mano** ([DependencyInjection.cs](backend/MediaOrganizer.Infrastructure/DependencyInjection.cs)):
el contenedor nativo de .NET no sabe registrar decoradores, así que la fábrica
se escribe explícita. Scrutor lo haría en una línea, pero sería una librería
nueva para tres líneas de código — la regla del proyecto es la herramienta más
simple que cumpla.

### 42.2 La política pura, otra vez (y por qué se movió una tabla de v1.2)

`LinkPreviewMapper` y `YtDlpErrorClassifier` no tocan red, disco ni BD: entra
un enum o un string, sale un veredicto. Se prueban sin yt-dlp instalado.

Lo interesante es de dónde salió `YtDlpErrorClassifier`: la tabla que traduce
los errores de yt-dlp **ya existía** desde v1.2, dentro de `YtDlpDownloader`.
La preview necesitaba exactamente la misma tabla. Copiarla habría dado dos
listas que divergen a la primera plataforma que cambie su mensaje de error, y
"privado" se leería distinto según quién preguntara. Se extrajo a Application y
ahora tiene dos consumidores. Lo mismo con `OpenGraphReader`, extraído de
`MetadataExtractor` (v1.3) porque la preview necesita del **mismo HTML** el
título y la miniatura, no solo la fecha.

> **La lección:** cuando un feature nuevo necesita algo que ya existe enterrado
> en una clase vieja, la respuesta casi nunca es copiarlo. El PRD lo pedía
> explícitamente ("infraestructura existente que este PRD reutiliza, NO
> reconstruir"), y así se ve en la práctica.

### 42.3 Un dato honesto vale más que un dato completo

La decisión de diseño más importante de esta fase no es técnica. La pregunta
del usuario al revisar el inbox es **"¿este link sigue vivo?"**, no "¿puedo
descargarlo?". Son distintas, y confundirlas hace daño:

- Un video con **DRM** (`NotAllowed`) no se puede descargar, pero el link abre
  perfectamente. Marcarlo ⛔ haría que el usuario borrara un link sano.
- Un fallo de **red** no dice nada del link, solo de la conexión.

Por eso **solo `PrivateOrDeleted` gana el ⛔**, y todo lo dudoso cae en ❓. Ante
la duda, no opinar: el usuario abre el link y decide, que es exactamente lo que
hacía antes de este feature. Un ❓ honesto no le quita nada; un ⛔ falso le
cuesta un link.

El mismo criterio explica **por qué los ❓ no se cachean**: un "no pudimos
saber" es justo el caso que el usuario querrá reintentar. Si se cacheara,
«Reintentar» devolvería el mismo fallo guardado sin tocar la red — un botón que
miente.

### 42.4 Cancelar lo que ya no se está mirando

La consulta tarda 2–5 s y el inbox se recorre rápido. Sin cancelación, avanzar
por diez links dejaría diez procesos yt-dlp consultando sitios que ya nadie
mira. Tres piezas encadenadas:

1. **Frontend** ([useLinkPreview.ts](frontend/src/features/inbox/useLinkPreview.ts)):
   la limpieza del `useEffect` llama `controller.abort()` al cambiar de item.
   El flag `active` evita además la carrera clásica — dos respuestas lentas que
   vuelven desordenadas y la vieja pisa a la nueva.
2. **Controller**: `CancellationToken` como parámetro de acción; ASP.NET lo
   cancela solo cuando el navegador aborta la llamada.
3. **Application** ([LinkPreviewService.cs](backend/MediaOrganizer.Application/Services/LinkPreviewService.cs)):
   `CreateLinkedTokenSource` combina ese token con el timeout de 15 s, y al
   dispararse cualquiera de los dos se mata el proceso yt-dlp y su árbol.

### 42.5 Cuando el código HTTP miente

Ver [COMANDOS.md, bug 12](COMANDOS.md). Facebook responde **200** sirviendo su
muro de login: 200 significa "te devolví una página", no "te devolví la página
que pediste". La detección mira el título y es, admitidamente, una heurística
frágil — registrada como tal en el snapshot para que nadie la descubra por
sorpresa dentro de seis meses.

---

## Apéndice: decisiones de alcance registradas

| Decisión | Resolución |
|---|---|
| JWT pese a que el PRD lo excluía de v1 | Incluido a pedido explícito (valor educativo) |
| Rutas inbox/organizado | Configurables desde la UI, persistidas en BD (RF-01) |
| Categorías | Una sola por elemento (coherente con carpetas físicas) |
| Links | Pegado manual **y** import de export `.txt` de WhatsApp |
| Estado global frontend | Context API, sin Zustand (justificación en §23) |
| Mapeo DTOs | Manual con métodos de extensión, sin AutoMapper (§7) |
| Papelera | Microsoft.VisualBasic FileIO (§19) |
| Librería de UI | Mantine, elegida sobre React-Bootstrap y MUI (§27) |
| Librerías extra aprobadas | react-router-dom, Microsoft.VisualBasic y Mantine |
| **v1.1** — Dictado por voz | El PRD base de dictado no existía; se implementó campo + dictado con la Web Speech API nativa (consultado). Única función que requiere internet (§30) |
| **v1.1** — Selección del video para un link | Selector/upload del navegador: el flujo real es "descargo manualmente → vuelvo → adjunto". Previsualización local sin subir; el original queda donde estaba (§31) |
| **v1.1** — Etiquetas | Globales (no por categoría), siguiendo la propuesta del propio PRD; "hashtag" y "etiqueta" como palabras de dictado |
| **v1.1** — Reclasificar y descripción | Convención "null = no tocar, vacío = borrar" para no perder descripciones al reclasificar desde la biblioteca |
| **v1.1** — Fase 2 del PRD de formato | Solo esquema de BD (CamposCategoria/ItemValoresCampo), sin UI — tal como lo pide el PRD (RF-F09) |
| **v1.2** — Motor de descarga | yt-dlp + ffmpeg en `tools/` dentro del proyecto (consultado): sin tocar el sistema, reversible (§33) |
| **v1.2** — Limpieza de duplicados | Solo bajo demanda con el botón, nunca automática (consultado); se conserva el más antiguo (propuesta del PRD) |
| **v1.2** — Calidad de descarga | Tope 1080p (propuesta del PRD aceptada), 500 MB y 60 s de timeout, configurables en appsettings |
| **v1.2** — NormalizedUrl | Asignación explícita (no automática en SaveChanges) para no chocar con el índice UNIQUE en updates ajenos (§32) |
| **v1.3** — Fecha de publicación | Vía yt-dlp metadatos + respaldo Open Graph, sin librería nueva; solo la fecha en v1 (título/autor a v2) (§35) |
| **v1.3** — Lote de fechas | Solo bajo demanda, con throttle entre links para no gatillar bloqueos; no reintenta los "sin fecha", sí los que fallan por red |
| **v1.4** — Estrategia de borrado | Carpeta "Para eliminar" propia de la app en vez de la Papelera de Windows (consultado); el usuario vacía manualmente; "Vaciar → Papelera" como red de seguridad (§36) |
| **v1.4** — Subcarpetas vacías del inbox | Se borran tras clasificar/eliminar, solo si quedaron vacías (consultado); nunca con contenido, nunca la raíz (§36) |
| **v1.4** — Organizado dentro del inbox | Prohibido por validación: el escaneo recursivo lo re-leería (§36) |
| **v1.5** — Flujo de entrada a espacios | Elegir espacio EN el login → credenciales de ese espacio → entrar (decidido por el usuario); los `.bat`/variables de entorno de la propuesta v1 quedaron descartados (§37) |
| **v1.5** — Carpetas compartidas entre espacios | Advertir nombrando al dueño + sugerir otra carpeta + continuar solo con confirmación (decidido por el usuario) |
| **v1.5** — Quitar espacios | Solo se quita de la lista; el `.db` y las carpetas nunca se borran automáticamente |
| **v1.8** — Iconos de categoría | Emoji asignable por categoría (consultado), con selector de paleta curada sin librería nueva (§40) |
| **v1.8** — Orden de botones | Alfabético por defecto + control "Más usadas"; "último usado" descartado por romper la memoria muscular (consultado) |
| **v1.8** — Preferencias de clasificar | Toggle rápido y orden en localStorage (de interfaz, no de negocio); el rápido solo aplica a videos (§40) |
| **v1.10** — Idioma del código | Inglés en código, esquema y contrato HTTP; español en comentarios educativos y UI; documentación bilingüe (decidido por el usuario) (§41) |
| **v1.10** — Migración del esquema | Escrita a mano con `RenameTable`/`RenameColumn`: el scaffolding de EF generaba `DropTable`+`CreateTable` y habría borrado los 15.151 items (§41.1) |
| **v1.10** — Nombres propios | NO se traducen: `Organizador`/`MediaOrganizer`, `organizador.db`, `espacios.json`, `_Para eliminar`, `.organizador-espacio` y las claves `organizador_token`/`organizador_email`. Son el nombre del producto o archivos que ya existen en el disco del usuario |
| **v1.10** — Palabras de dictado | `hashtag` y `etiqueta` siguen en español en `DICTATION_REGEX`: son lo que el usuario **pronuncia**, no código |
| **v1.10** — Novedades históricas | Las secciones v1.1–v1.9 conservan los nombres de su época (son el registro de lo que pasó); la GUIA-TECNICA trae la tabla de equivalencias |
| **v1.10** — Documentación bilingüe | Un `.en.md` por documento (decidido por el usuario), asumiendo el riesgo de que dos copias diverjan — el mismo que la metodología advierte |
| **v1.11** — Preview automática, no bajo demanda | Al mostrarse el link se consulta sola (propuesta del PRD aceptada). Alternativa: botón «Previsualizar». Se eligió automática por comodidad y es **explícitamente reversible**: si los 2–5 s molestan, se quita el disparo del `useEffect` y queda el botón (§42) |
| **v1.11** — Metadatos de preview NO persistidos | Se muestran y se cachean solo en memoria; **sin migración**. Alternativa: columna/tabla nueva. Se descartó para no agrandar el esquema y porque la disponibilidad caduca rápido: persistirla daría información vieja con cara de dato fresco (§42) |
| **v1.11** — Miniatura remota, no descargada | El `<img>` apunta a la URL del sitio. Alternativa: cachear en disco, descartada por tocar el disco del usuario y ocupar espacio para datos efímeros |
| **v1.11** — yt-dlp primario, Open Graph respaldo | Un solo flujo cubre metadatos ricos (duración, canal) y disponibilidad, reutilizando `DownloadErrorType`. Alternativa descartada: player embebido (oEmbed/iframe), frágil por plataforma (solo YouTube es fiable) |
| **v1.11** — Solo `PrivateOrDeleted` da ⛔ | La pregunta del usuario es "¿este link sigue vivo?", no "¿puedo descargarlo?". Un video con DRM no se descarga pero el link abre bien; marcarlo ⛔ haría borrar links sanos. Ante la duda, ❓ (§42) |
| **v1.11** — Los ❓ no se cachean | Un "unknown" es justo lo que el usuario querrá reintentar; cachearlo haría que «Reintentar» devolviera el mismo fallo sin tocar la red — un botón que miente. Solo se cachean los veredictos concluyentes (§42) |
| **v1.11** — Muro de login por heurística | Facebook/Instagram responden 200 sirviendo su pantalla de login, así que el código HTTP no basta y se mira el título. Es frágil por diseño y está documentado como tal en el snapshot (§42, bug 12) |
| **v1.11** — Decorador de caché armado a mano | El contenedor nativo de .NET no registra decoradores; Scrutor lo haría en una línea pero es una librería nueva para tres líneas de fábrica. Se armó a mano en `AddInfrastructure` (§42) |
