# 🏛️ ARQUITECTURA.md — Diagramas y explicación de la arquitectura

> 🇬🇧 English version: [ARQUITECTURA.en.md](ARQUITECTURA.en.md)
>
> 🔤 **Nota v1.10.** Las secciones **1–9 describen el sistema de hoy** (nombres en inglés). Las secciones **10–14 son historia** y conservan los nombres de su época a propósito; la tabla de equivalencias está en la [GUIA-TECNICA](GUIA-TECNICA.md#novedades-v110--renombrado-es--en).

Documento de estudio: explica **qué arquitectura** se usó en el backend y en el frontend, **cómo se comunican**, **qué elementos** hay en cada parte, y **por qué** se implementó así.

> **Cómo ver los diagramas.** Están escritos en **Mermaid** (texto que se convierte en diagrama). Se ven renderizados:
> - en **GitHub** (automático al abrir el `.md`),
> - en **VS Code** con la extensión *Markdown Preview Mermaid Support*,
> - o pegando el bloque en **https://mermaid.live**.
>
> Si abres el archivo en el Bloc de notas verás el texto del diagrama; por eso cada uno lleva debajo su explicación en palabras.

---

## Índice

1. [Respuesta rápida: ¿monolito o microservicios?](#1-respuesta-rápida-monolito-o-microservicios)
2. [Diagrama 1 — Vista global (cómo se despliega y comunica todo)](#2-diagrama-1--vista-global)
3. [Diagrama 2 — Arquitectura del backend (Clean Architecture)](#3-diagrama-2--arquitectura-del-backend-clean-architecture)
4. [Diagrama 3 — Flujo de una petición en el backend](#4-diagrama-3--flujo-de-una-petición-en-el-backend)
5. [Diagrama 4 — Arquitectura del frontend (por features)](#5-diagrama-4--arquitectura-del-frontend-por-features)
6. [Diagrama 5 — Flujo de datos dentro de una feature](#6-diagrama-5--flujo-de-datos-dentro-de-una-feature)
7. [Diagrama 6 — Comunicación front ↔ back (secuencia real)](#7-diagrama-6--comunicación-front--back-secuencia-completa)
8. [Diagrama 7 — Autenticación con JWT](#8-diagrama-7--autenticación-con-jwt)
9. [Tabla de elementos y su responsabilidad](#9-tabla-de-elementos-y-su-responsabilidad)
10. [🆕 Cambios v1.1 — cómo la arquitectura absorbió tres features nuevos](#10-cambios-v11--cómo-la-arquitectura-absorbió-tres-features-nuevos)
11. [🆕 Cambios v1.2 — duplicados y el primer proceso en segundo plano](#11-cambios-v12--duplicados-y-el-primer-proceso-en-segundo-plano)
12. [🆕 Cambios v1.3 — fecha de publicación: reutilizar en vez de agregar](#12-cambios-v13--fecha-de-publicación-reutilizar-en-vez-de-agregar)
13. [🆕 Cambios v1.4 — el ciclo de vida completo del archivo](#13-cambios-v14--el-ciclo-de-vida-completo-del-archivo)
14. [🆕 Cambios v1.5 — espacios de trabajo: la conexión deja de ser constante](#14-cambios-v15--espacios-de-trabajo-la-conexión-deja-de-ser-constante)
15. [🔤 Cambios v1.10 — el renombrado que atravesó las cuatro capas](#15-cambios-v110--el-renombrado-que-atravesó-las-cuatro-capas)

---

## 1. Respuesta rápida: ¿monolito o microservicios?

**Lo que se construyó es un _monolito modular_ con un frontend desacoplado. NO son microservicios.** Conviene entender bien la diferencia, porque la spec original decía "microservicio" y aquí hay un matiz.

| | **Monolito** (lo que tienes) | **Microservicios** |
|---|---|---|
| Unidades desplegables | **Una sola** (la Web API) | **Muchas**, independientes |
| Comunicación interna | Llamadas a métodos en memoria | Red (HTTP/colas) entre servicios |
| Base de datos | Una | Normalmente una por servicio |
| Se levanta con | Un comando (`dotnet run`) | Orquestador (Docker/Kubernetes…) |
| Complejidad operativa | Baja | Alta (red, fallos parciales, versiones) |

**¿Por qué un monolito es la decisión correcta aquí (y no un defecto)?**
- La app es **local, monousuario, para una PC**. Los microservicios resuelven problemas de *escala* y de *equipos grandes desplegando por separado* — nada de eso aplica.
- El PRD exige **"un solo comando para levantar la app"** y **local-first**. Un monolito cumple eso; microservicios lo contradirían (varios procesos, red, orquestación).
- Partir esto en servicios agregaría latencia de red, fallos distribuidos y complejidad, **sin ningún beneficio**.

**Entonces, ¿de dónde sale la palabra "microservicio"?** El backend es **un servicio pequeño y enfocado**, y por dentro está **muy modularizado** con *Clean Architecture* (4 capas separadas). Eso le da varias **ventajas que se asocian a microservicios** —separación de responsabilidades, testabilidad, poder cambiar una pieza sin tocar las demás— **pero sin el costo de la red**. Es lo mejor de ambos mundos para este caso: se le suele llamar **"monolito modular"** o *modular monolith*.

> 💡 **Para estudiar:** "Clean Architecture" (cómo está organizado por dentro) es una cosa; "monolito vs microservicios" (cuántas unidades desplegables hay) es otra distinta. Puedes tener un monolito con Clean Architecture (este caso) o microservicios con Clean Architecture cada uno. No son lo mismo.

El **frontend** es una **SPA (Single Page Application)** servida aparte por Vite. Backend y frontend están **desacoplados**: se comunican solo por HTTP/JSON. Eso sí es una separación real (dos procesos), pero es la separación clásica *cliente/servidor*, no microservicios.

---

## 2. Diagrama 1 — Vista global

Cómo se despliega y comunica todo, corriendo en tu PC.

```mermaid
flowchart LR
    subgraph PC["🖥️ Tu PC (Windows) — todo local"]
        subgraph Browser["🌐 Navegador · localhost:5173"]
            SPA["React SPA (Vite)<br/>Mantine · axios · react-router"]
        end
        subgraph Proc["⚙️ Proceso backend · localhost:5058"]
            API["ASP.NET Core Web API<br/><b>1 solo servicio = monolito</b>"]
        end
        DB[("🗄️ SQLite<br/>organizador.db")]
        FS["📁 Carpetas reales<br/>Inbox · Organizado"]
    end

    SPA -->|"HTTP + JSON<br/>(token JWT en la cabecera)"| API
    API -->|"lee/escribe metadatos<br/>(EF Core)"| DB
    API -->|"mueve/lee archivos<br/>(System.IO)"| FS
    API -->|"streaming de video/imagen"| SPA
```

**Qué muestra.** Tres piezas en tu máquina: el **navegador** (interfaz), el **proceso backend** (la única unidad desplegable — de ahí "monolito"), y dos **fuentes de datos**: la BD SQLite (metadatos) y el disco (los archivos reales). El navegador nunca toca la BD ni el disco directamente: **todo pasa por la API**. Esa es la frontera de seguridad y la razón por la que la app necesita un backend real (los "artifacts" de navegador no pueden mover archivos).

**Por qué así.** El PRD exige acceso real al sistema de archivos → hace falta un backend. Local-first → todo en `localhost`, sin nube. El disco es la fuente de verdad de los archivos y la BD guarda solo metadatos (si se pierde la BD, los archivos siguen organizados).

---

## 3. Diagrama 2 — Arquitectura del backend (Clean Architecture)

El backend está dividido en **4 capas**. La regla de oro: **las flechas de dependencia apuntan siempre hacia adentro**, hacia el núcleo (Domain). El núcleo no sabe nada del exterior.

```mermaid
flowchart TB
    subgraph API["🔵 API — capa externa (HTTP)"]
        A1["Controllers · Middleware · Program.cs<br/>JWT · Swagger · CORS"]
    end
    subgraph INFRA["🟢 Infrastructure — detalles técnicos"]
        I1["AppDbContext (EF Core) · Repositorios<br/>FileSystemService · JwtTokenGenerator · PBKDF2"]
    end
    subgraph APP["🟡 Application — casos de uso"]
        P1["Services · DTOs · Validators<br/>Interfaces (IFileSystemService, IUnitOfWork...)"]
    end
    subgraph DOM["🔴 Domain — núcleo del negocio"]
        D1["Entities · Enums<br/>Interfaces de repositorio"]
    end

    API --> APP
    API --> INFRA
    INFRA --> APP
    APP --> DOM
    INFRA -. "implementa las interfaces<br/>definidas en Domain/Application" .-> DOM
```

**Cómo se leen las capas (de adentro hacia afuera):**

| Capa | Contiene | Depende de | Regla |
|---|---|---|---|
| 🔴 **Domain** | Entidades (`MediaItem`, `Category`, `User`), enums, interfaces de repositorio | **Nada** | Cero paquetes externos. Es puro negocio. |
| 🟡 **Application** | Servicios (casos de uso), DTOs, validadores, **interfaces** de servicios (`IFileSystemService`, `IJwtTokenGenerator`) | Solo Domain | Define *qué* hace la app, no *cómo*. |
| 🟢 **Infrastructure** | EF Core + SQLite, acceso a disco, JWT, hashing | Application (y Domain) | *Implementa* las interfaces. Aquí viven los "detalles". |
| 🔵 **API** | Controladores, middleware, `Program.cs` | Todas | La puerta HTTP. Ensambla todo (composition root). |

**El truco clave — Inversión de Dependencias (la "D" de SOLID):** fíjate en la flecha punteada. Infrastructure *implementa* interfaces que se declaran **más adentro** (en Application/Domain). Por eso `MediaItemService` (Application) puede usar `IFileSystemService` sin saber que detrás hay `System.IO` de Windows. Resultado: puedes cambiar SQLite por otra BD, o el modo de borrado, **tocando solo Infrastructure**, sin que el negocio se entere.

**Por qué así.** Aísla la lógica de negocio de los frameworks. La regla más delicada del PRD ("mover el archivo primero, escribir la BD después, revertir si falla") vive en Application contra interfaces → es **testeable sin BD ni disco reales**.

---

## 4. Diagrama 3 — Flujo de una petición en el backend

Qué atraviesa una petición HTTP desde que entra hasta que toca los datos. El orden del pipeline importa.

```mermaid
flowchart LR
    Cliente["🌐 Cliente<br/>(navegador)"]
    MW["🛡️ Exception<br/>Middleware"]
    AUTH["🔑 Autenticación<br/>JWT"]
    CTRL["🎮 Controller"]
    SVC["⚙️ Service<br/>(Application)"]
    REPO["📚 IUnitOfWork /<br/>IRepository"]
    IFS["💾 IFileSystem<br/>Service"]
    EF["EF Core"]
    DB[("🗄️ SQLite")]
    DISK["📁 Disco"]

    Cliente -->|"HTTP + JWT"| MW
    MW --> AUTH
    AUTH -->|"[Authorize] OK"| CTRL
    CTRL --> SVC
    SVC --> REPO
    SVC --> IFS
    REPO --> EF --> DB
    IFS --> DISK
    SVC -.->|"DTO (respuesta JSON)"| Cliente
```

**Recorrido, paso a paso:**
1. **ExceptionMiddleware** envuelve todo en un try/catch: cualquier error se traduce a un código HTTP limpio (404/409/500) en un solo lugar.
2. **Autenticación JWT** valida el token; si el endpoint tiene `[Authorize]` y no hay token válido → **401** antes de llegar al controlador.
3. **Controller** (capa delgada): recibe el HTTP, llama al servicio, devuelve el resultado. No tiene lógica de negocio.
4. **Service** (Application): orquesta el caso de uso. Habla con los datos **solo a través de interfaces** (`IUnitOfWork`, `IFileSystemService`).
5. **Infrastructure** ejecuta lo concreto: EF Core traduce a SQL contra SQLite; `FileSystemService` mueve/lee archivos.
6. La respuesta vuelve como **DTO** serializado a JSON (nunca la entidad de BD directa).

**Por qué así.** Cada eslabón tiene una única responsabilidad. La seguridad (JWT) y los errores (middleware) son transversales y se resuelven una vez, no en cada controlador.

---

## 5. Diagrama 4 — Arquitectura del frontend (por features)

El frontend se organiza **por funcionalidad** (feature-folder), no por tipo de archivo. Cada feature agrupa su página, su hook, su servicio y sus tipos.

```mermaid
flowchart TB
    MAIN["main.tsx<br/>MantineProvider · BrowserRouter · AuthProvider"]
    APP["App.tsx<br/>(definición de rutas)"]
    PROT["ProtectedRoute<br/>(¿hay sesión?)"]
    LAYOUT["Layout<br/>(barra de navegación + Outlet)"]

    MAIN --> APP
    APP --> PROT
    PROT --> LAYOUT

    subgraph FEATURES["📂 features/ — cada una es autocontenida"]
        AUTH["auth/<br/>Context · hooks · Login · Register"]
        INBOX["inbox/<br/>Page · useInbox · service"]
        LINKS["links/<br/>Page · service"]
        BIB["library/<br/>Page · useLibrary · service"]
        CAT["categories/<br/>Page · useCategories · service"]
        CFG["settings/<br/>Page · service"]
    end

    LAYOUT --> FEATURES

    subgraph SHARED["🔧 Transversal (usado por varias features)"]
        COMP["components/<br/>StarRating · MediaPreview · Layout"]
        LIB["lib/apiClient.ts<br/>(axios + interceptores)"]
        TYPES["types.ts<br/>(tipos espejo de los DTOs)"]
    end

    FEATURES --> SHARED
```

**Qué muestra.** Arriba, el "cableado" (providers y router). En medio, las **features** independientes. Abajo, lo **compartido**: componentes reutilizables, el cliente de API central y los tipos. Una feature solo "asciende" algo a `components/`/`lib/` cuando lo usan dos o más (así llegaron ahí `StarRating` y `MediaPreview`).

**Por qué así.** Para trabajar en "links" abres una sola carpeta; borrar una feature es borrar su carpeta. La alternativa (carpetas globales `components/`, `hooks/`, `services/`) dispersa cada funcionalidad por todo el árbol. Escala mejor a medida que crece la app.

---

## 6. Diagrama 5 — Flujo de datos dentro de una feature

El patrón que se repite en todas las features: **la lógica baja en capas**, igual que en el backend pero en pequeño.

```mermaid
flowchart LR
    PAGE["🖼️ Componente/Page<br/>(solo renderiza)"]
    HOOK["🪝 custom hook<br/>(useInbox, useLibrary)"]
    SVC["📡 service<br/>(inboxService)"]
    AX["🔌 apiClient<br/>(axios central)"]
    API["backend"]

    PAGE -->|"usa"| HOOK
    HOOK -->|"llama"| SVC
    SVC -->|"pide"| AX
    AX -->|"interceptor añade<br/>el token JWT"| API
    API -.->|"JSON tipado"| PAGE
```

**Separación de responsabilidades en el frontend:**
- **Page / componente:** solo pinta la interfaz y captura eventos. Casi sin lógica.
- **Custom hook:** guarda el estado y la mecánica (ej. `useInbox` maneja la cola de revisión: elemento actual, avanzar, saltar). Reutilizable y testeable aparte.
- **Service:** las llamadas HTTP tipadas de esa feature. Nadie usa axios directo.
- **apiClient:** una única instancia de axios con **interceptores** que ponen el JWT en cada request y manejan el 401 (sesión vencida) en un solo lugar.

**Por qué así.** Es el mismo principio del backend (cada capa una responsabilidad). Cambiar la UI no toca la lógica; cambiar una llamada HTTP no toca los componentes.

---

## 7. Diagrama 6 — Comunicación front ↔ back (secuencia completa)

El caso real más rico: **clasificar un video** (asignar categoría y moverlo). Muestra cómo viajan el JWT y los DTOs, y la regla de "mover primero, guardar después".

```mermaid
sequenceDiagram
    actor U as 👤 Usuario
    participant UI as InboxPage
    participant H as useInbox
    participant S as inboxService
    participant AX as apiClient (axios)
    participant C as ItemsController
    participant SV as MediaItemService
    participant FS as FileSystemService
    participant DB as SQLite

    U->>UI: clic "✔ Clasificar y mover"
    UI->>H: classify(id, categoryId, stars)
    H->>S: classify(...)
    S->>AX: POST /api/items/{id}/classify
    Note over AX: interceptor añade<br/>Authorization: Bearer <JWT>
    AX->>C: HTTP POST + JSON (DTO)
    C->>SV: ClassifyAsync(id, request)
    SV->>FS: MoveFile (1º el disco)
    FS-->>SV: ruta final (renombra si hay colisión)
    SV->>DB: guardar metadatos (2º la BD)
    DB-->>SV: ok
    SV-->>C: MediaItemDto
    C-->>AX: 200 OK + JSON
    AX-->>UI: item clasificado
    UI->>UI: quita de la cola y avanza al siguiente
```

**Qué enseña este diagrama:**
- **El JWT es automático:** el interceptor de axios lo añade; ningún componente se ocupa de la autenticación.
- **DTOs en ambos sentidos:** va un DTO de petición (categoría + estrellas), vuelve un DTO de respuesta (el item actualizado). Nunca viaja la entidad cruda de la BD.
- **Movimiento atómico (PRD 8.4):** el orden `disco → BD` es deliberado. Si al mover hay un nombre repetido, se renombra (`archivo (2).mp4`); si la BD fallara tras mover, el servicio revierte el movimiento. Nunca se sobrescribe ni se pierde un archivo.
- **La UI reacciona:** al recibir el OK, el hook quita el elemento de la cola y avanza — el flujo de revisión del PRD.

---

## 8. Diagrama 7 — Autenticación con JWT

Cómo se obtiene la sesión y cómo se usa después en cada petición.

```mermaid
sequenceDiagram
    actor U as 👤 Usuario
    participant UI as LoginPage
    participant CTX as AuthContext
    participant API as AuthController
    participant H as PasswordHasher
    participant J as JwtTokenGenerator

    U->>UI: email + contraseña
    UI->>CTX: login(email, password)
    CTX->>API: POST /api/auth/login
    API->>H: Verificar(password, hash guardado)
    H-->>API: ✔ coincide
    API->>J: GenerarToken(usuario)
    J-->>API: JWT firmado (expira en 8 h)
    API-->>CTX: { token, email }
    CTX->>CTX: guarda el token en localStorage
    Note over CTX,API: A partir de aquí, cada petición lleva<br/>"Authorization: Bearer <JWT>" (interceptor)<br/>y el backend valida la firma en [Authorize]
```

**Puntos clave:**
- La contraseña **nunca** se guarda en texto plano: se compara contra un **hash PBKDF2** con sal (irreversible).
- El **JWT** es un token firmado con la clave del servidor: lleva el id/email del usuario y una expiración. El servidor **no guarda sesiones** (autenticación *sin estado*): valida el token matemáticamente en cada request.
- El token se guarda en `localStorage`, así la sesión **sobrevive a recargar la página**. Si expira o es inválido, el interceptor de respuesta manda al login.

**Por qué así.** El PRD original excluía la autenticación de la v1; se incluyó a pedido explícito con fin educativo. JWT es el estándar de facto para APIs y encaja con una SPA (sin cookies de servidor, sin estado).

---

## 9. Tabla de elementos y su responsabilidad

Referencia rápida de cada pieza y en qué diagrama aparece.

### Backend

| Elemento | Capa | Responsabilidad |
|---|---|---|
| `Program.cs` | API | Composition root: registra DI, JWT, Swagger, CORS y arma el pipeline |
| `*Controller` | API | Traducir HTTP ↔ llamadas a servicios (capa delgada) |
| `ExceptionHandlingMiddleware` | API | Convertir excepciones en códigos HTTP en un solo lugar |
| `*Service` | Application | Lógica de negocio (casos de uso) |
| DTOs | Application | Objetos de entrada/salida (aíslan las entidades) |
| Validators (FluentValidation) | Application | Reglas de validación declarativas |
| Interfaces (`IFileSystemService`…) | Application | Contratos que Infrastructure implementa |
| Entities / Enums | Domain | Modelo puro del negocio |
| `AppDbContext` + Repositorios | Infrastructure | Acceso a datos con EF Core → SQLite |
| `FileSystemService` | Infrastructure | Mover/leer/borrar archivos, papelera de Windows |
| `JwtTokenGenerator` / `Pbkdf2PasswordHasher` | Infrastructure | Emitir tokens / hashear contraseñas |

### Frontend

| Elemento | Ubicación | Responsabilidad |
|---|---|---|
| `main.tsx` | raíz | Montar providers (Mantine, Router, Auth) |
| `App.tsx` | raíz | Definir rutas públicas y protegidas |
| `ProtectedRoute` | features/auth | Bloquear rutas sin sesión |
| `AuthContext` / `useAuth` | features/auth | Estado global de sesión |
| `*Page` | cada feature | Renderizar la interfaz |
| `use*` (custom hooks) | cada feature | Estado y lógica reutilizable |
| `*Service` | cada feature | Llamadas HTTP tipadas |
| `lib/apiClient.ts` | transversal | axios central + interceptores de JWT |
| `components/` | transversal | UI reutilizable (StarRating, MediaPreview, Layout) |
| `types.ts` | transversal | Tipos espejo de los DTOs del backend |

---

## 10. Cambios v1.1 — cómo la arquitectura absorbió tres features nuevos

*Sección agregada en julio 2026, al implementar los PRDs de descripción híbrida, búsqueda ampliada y link→video (en `docs/prd/`). Se documenta como adición: todo lo anterior sigue vigente.*

**La lección de estudio más importante de la v1.1:** los tres features entraron **sin cambiar la estructura** de los diagramas 1–5. No se agregaron capas ni se movieron responsabilidades; solo se agregaron piezas *dentro* de cada capa existente. Eso es exactamente lo que promete Clean Architecture: el costo de un feature nuevo es proporcional al feature, no al tamaño del sistema.

### 10.1 Diagrama 8 — Qué se agregó en cada capa (v1.1)

```mermaid
flowchart TB
    subgraph API["🔵 API"]
        A["+ EtiquetasController<br/>+ PUT items/{id}/descripcion<br/>+ POST items/{id}/convertir-a-video (multipart)"]
    end
    subgraph APP["🟡 Application"]
        B["+ EtiquetaService (sincroniza hashtags↔etiquetas)<br/>+ HashtagExtractor (regex)<br/>~ BibliotecaService (parsea #tags y términos AND)<br/>~ MediaItemService (+ConvertirLinkAVideo, +ActualizarDescripcion)"]
    end
    subgraph DOM["🔴 Domain"]
        C["+ Etiqueta · ItemEtiqueta (N:M)<br/>+ CampoCategoria · ItemValorCampo (fase 2, sin UI)<br/>+ TextoNormalizador<br/>~ MediaItem (+Descripcion, +UrlOrigen, +columnas sombra)"]
    end
    subgraph INFRA["🟢 Infrastructure"]
        D["+ EtiquetaRepository<br/>~ AppDbContext (override SaveChanges: normalización)<br/>~ FileSystemService (+GuardarStreamAsync)<br/>+ migración DescripcionEtiquetasYConversionLinks"]
    end
    subgraph FRONT["⚛️ Frontend"]
        E["+ DescripcionInput (hashtags + dictado Web Speech)<br/>+ TextoResaltado · + lib/itemsApi<br/>~ Inbox/Links (adjuntar video) · ~ Biblioteca (búsqueda viva)"]
    end

    API --> APP --> DOM
    INFRA --> APP
    FRONT -->|HTTP| API
```

**Cómo leerlo:** `+` = pieza nueva, `~` = pieza existente extendida. Nótese que las entidades nuevas están en Domain, sus contratos en Domain/Application y sus implementaciones en Infrastructure — cada cosa en la capa que le corresponde según las reglas de los diagramas 2 y 3.

### 10.2 Diagrama 9 — Modelo de datos tras la v1.1

```mermaid
erDiagram
    CATEGORIA ||--o{ MEDIA_ITEM : "clasifica"
    MEDIA_ITEM ||--o{ ITEM_ETIQUETA : ""
    ETIQUETA ||--o{ ITEM_ETIQUETA : ""
    CATEGORIA ||--o{ CAMPO_CATEGORIA : "fase 2 (sin UI)"
    MEDIA_ITEM ||--o{ ITEM_VALOR_CAMPO : "fase 2 (sin UI)"
    CAMPO_CATEGORIA ||--o{ ITEM_VALOR_CAMPO : ""

    MEDIA_ITEM {
        int Id PK
        string Tipo "video|imagen|link|archivo"
        string Nombre
        string Descripcion "v1.1: texto con #tags inline"
        string DescripcionNormalizada "v1.1: sombra p/ busqueda"
        string NombreNormalizado "v1.1: sombra p/ busqueda"
        string UrlOrigen "v1.1: URL si nacio como link"
    }
    ETIQUETA {
        int Id PK
        string Nombre UK "normalizada: rapido"
        string Display "como se escribio: Rápido"
    }
    ITEM_ETIQUETA {
        int ItemId PK
        int EtiquetaId PK
    }
```

**Decisiones visibles aquí:** la relación N:M items↔etiquetas con tabla de unión explícita; las columnas "sombra" normalizadas porque SQLite no quita acentos en SQL (las mantiene automáticamente el `SaveChangesAsync` del DbContext); y las tablas de la fase 2 creadas por adelantado **a pedido del PRD** (RF-F09: "no migrar después") pero sin ninguna UI — están dibujadas con línea de "sin uso".

### 10.3 Diagrama 10 — Secuencia: convertir un link en video (RF-L04)

```mermaid
sequenceDiagram
    actor U as 👤 Usuario
    participant UI as Inbox/Links Page
    participant AX as apiClient (axios)
    participant C as ItemsController
    participant SV as MediaItemService
    participant FS as FileSystemService
    participant DB as SQLite

    Note over U: vio el link, descargó el video<br/>por su cuenta (Descargas)
    U->>UI: "🎬 Agregar video" + elige archivo
    UI->>UI: preview con URL.createObjectURL<br/>(local: AÚN no se subió nada)
    U->>UI: categoría + estrellas + descripción → Confirmar
    UI->>AX: POST /items/{id}/convertir-a-video<br/>(multipart: archivo + campos)
    AX->>C: HTTP + JWT
    C->>SV: ConvertirLinkAVideoAsync(stream, ...)
    SV->>FS: 1º GuardarStreamAsync → carpeta de la categoría<br/>(colisión → "nombre (2).mp4")
    SV->>DB: 2º tipo link→video · UrlOrigen=Url · Url=null<br/>+ clasificación + etiquetas
    alt la BD falla
        SV->>FS: borrar la copia escrita<br/>(el link queda intacto)
    end
    SV-->>UI: MediaItemDto (tipo: video, urlOrigen visible)
```

**Qué enseña:** la previsualización es local (si el usuario cancela, *nunca existió* transferencia — la atomicidad del caso borde sale gratis del diseño); el servidor repite el patrón "disco primero, BD después, revertir si falla" del PRD principal 8.4; y la trazabilidad link→video queda en `UrlOrigen` (una sola convención: `Url` se limpia).

### 10.4 ¿Sigue siendo un monolito? Sí — y la v1.1 lo confirma

Los tres features tocaron búsqueda, etiquetas, archivos y BD a la vez. En microservicios eso habría significado coordinar 3–4 servicios, versionar contratos entre ellos y una transacción distribuida para la conversión link→video. En el monolito modular fue: una migración, servicios nuevos en sus capas, y **una sola transacción local** para la operación atómica. Para una app local monousuario, la decisión de la sección 1 se revalida.

---

## 11. Cambios v1.2 — duplicados y el primer proceso en segundo plano

*Sección agregada en julio 2026 al implementar los PRDs de links duplicados y descarga directa (en `docs/prd/`). Aditiva: todo lo anterior sigue vigente.*

La novedad arquitectónica de la v1.2 es que la app ejecuta por primera vez **trabajo que no cabe en una petición HTTP**: una descarga puede tardar minutos. Eso introdujo dos piezas nuevas en el mapa: un **proceso externo** (yt-dlp) y un **servicio con estado** que vive entre peticiones.

### 11.1 Diagrama 11 — La descarga directa, de punta a punta

```mermaid
sequenceDiagram
    actor U as 👤 Usuario
    participant UI as Inbox/Links Page
    participant HK as useDescargaVideo (hook)
    participant C as DescargasController
    participant DS as DescargaService<br/>(SINGLETON con estado)
    participant YT as yt-dlp.exe<br/>(proceso externo, tools/)
    participant SV as MediaItemService<br/>(scope propio)
    participant FS as Disco

    U->>UI: categoría + ⬇ "Descargar y guardar"
    UI->>C: POST /api/descargas
    C->>DS: IniciarAsync(item, clasificación)
    DS-->>C: 202 Accepted (vuelve al instante)
    DS->>YT: lanza proceso (args: calidad≤1080p,<br/>tope 500MB, salida a descargas_tmp/guid/)

    loop cada 600 ms mientras hay descarga
        HK->>C: GET /api/descargas/actual
        C->>DS: Estado
        DS-->>HK: { fase: descargando, 43% }
        YT-->>DS: stdout "[download] 43%" (parseado)
    end

    alt éxito
        YT-->>DS: exit 0 + archivo.mp4
        DS->>SV: ConvertirLinkDesdeArchivoLocal (scope nuevo)
        SV->>FS: MOVER tmp → Organizado/Categoría/
        SV-->>DS: MediaItemDto (tipo video, urlOrigen)
        DS-->>HK: { fase: exito } → la UI avanza
    else fallo / cancelar / timeout 60s sin progreso
        DS->>YT: Kill (árbol de procesos)
        DS->>FS: borrar descargas_tmp/guid/
        DS-->>HK: { fase: error, mensaje, motivo }<br/>o estado limpio si canceló
        Note over UI: el link queda INTACTO con la<br/>clasificación en pantalla (RF-D08)
    end
```

**Qué enseña:** (1) el patrón *iniciar + polling* — la petición que inicia no espera el resultado; (2) el singleton `DescargaService` es legítimo porque el PRD fija "una descarga a la vez", y abre **scopes propios** para tocar la BD (un singleton no puede capturar el DbContext scoped); (3) el fallo es un estado de primera clase con salida al flujo manual, no una excepción; (4) la conversión final **reutiliza** el servicio de la v1.1 — el feature nuevo se apoyó en el anterior sin duplicarlo.

### 11.2 Dónde encajó cada pieza (mismas capas de siempre)

| Pieza nueva | Capa | Por qué ahí |
|---|---|---|
| `UrlNormalizador` | 🔴 Domain | Lógica pura sin dependencias (la usan Application e Infrastructure) |
| `UrlNormalizada` + índice UNIQUE | 🔴/🟢 | La regla "cada URL una sola vez" vive hasta en la BD (red de seguridad del PRD) |
| Dedup al ingresar + limpieza + backfill | 🟡 Application | Son casos de uso (LinkService) |
| `IVideoDownloader` (contrato) | 🟡 Application | Puerto de salida: Application no sabe qué es yt-dlp |
| `YtDlpDownloader` (Process) | 🟢 Infrastructure | Detalle técnico: proceso externo, parseo, mapeo de errores |
| `DescargaService` (estado + watchdog) | 🟡 Application | Orquesta el caso de uso completo descargar→convertir |
| `DescargasController` (202 + polling) | 🔵 API | Traducción HTTP del patrón asíncrono |
| `useDescargaVideo` | ⚛️ lib/ compartido | Lo usan 2 features (inbox y links) → asciende a lib, regla de siempre |
| yt-dlp.exe / ffmpeg.exe | 📦 `tools/` | Fuera de las capas: binarios externos, dentro del proyecto (decisión consultada) |

---

## 12. Cambios v1.3 — fecha de publicación: reutilizar en vez de agregar

*Sección agregada al implementar el PRD "Fecha de publicación" (en `docs/prd/`). Aditiva.*

La lección de la v1.3 es lo **poco** que hizo falta construir de cero. El feature necesitaba: (a) consultar metadatos de una URL y (b) recorrer el inbox en segundo plano. Ambas capacidades ya existían en formas cercanas — el motor yt-dlp (§11) y el patrón singleton+polling de la descarga — así que el feature fue en gran medida **recombinar piezas existentes**.

```mermaid
flowchart LR
    subgraph Nuevo["Lo genuinamente nuevo"]
        MX["IMetadataExtractor + MetadataExtractor<br/>(yt-dlp --dump-json + Open Graph)"]
        BATCH["ActualizacionFechasService<br/>(lote con throttle)"]
        COL["FechaPublicacion +<br/>FechaPublicacionConsultada"]
    end
    subgraph Reutilizado["Reutilizado tal cual"]
        YT["yt-dlp.exe en tools/ (v1.2)"]
        PAT["patrón singleton + polling (v1.2)"]
        HK["hook de polling del frontend (v1.2)"]
    end
    MX -.usa.-> YT
    BATCH -.copia el patrón de.-> PAT
    BATCH --> MX
    HK -.plantilla de.-> HKF["useActualizacionFechas"]
```

**Por qué encaja sin fricción:** el puerto `IVideoDownloader` de la v1.2 ya había demostrado el patrón "proceso externo detrás de una interfaz que no lanza, devuelve resultado tipificado". `IMetadataExtractor` es el mismo molde para otra operación de yt-dlp. Y el lote es `DescargaService` con un bucle y un `Task.Delay` de throttle. En el frontend, `useActualizacionFechas` es `useDescargaVideo` con otro endpoint. **Cuando la arquitectura es buena, el tercer feature parecido cuesta la mitad que el primero** — eso es lo que se ve aquí.

**Un matiz de robustez que salió al probar** (documentado como aprendizaje): la primera versión no enlazaba el token de cancelación del lote con el timeout de cada consulta, así que cancelar no interrumpía el link en curso y dejaba un yt-dlp huérfano. Se corrigió con `CreateLinkedTokenSource` + `Kill(entireProcessTree)` (ver §35 de CONCEPTOS). Probar de verdad —no solo compilar— es lo que destapa estas cosas.

---

## 13. Cambios v1.4 — el ciclo de vida completo del archivo

*Sección agregada al implementar el PRD "Inbox recursivo y papelera propia" (en `docs/prd/`). Aditiva.*

La v1.4 no agregó piezas arquitectónicas nuevas: **profundizó la capa de sistema de archivos**, que es el corazón físico de la app. Con ella, el ciclo de vida de un archivo quedó completo y simétrico:

```mermaid
flowchart LR
    SUB["📂 Inbox\\sub\\carpetas\\<br/>(a cualquier nivel)"]
    SCAN["Escaneo RECURSIVO<br/>(AllDirectories + exclusiones)"]
    CLAS["Clasificar"]
    ORG["📁 Organizado\\Categoría\\"]
    DEL["Eliminar"]
    PAP["🗑 _Para eliminar\\<br/>(papelera de la app)"]
    WIN["♻️ Papelera de Windows"]
    USER["👤 borrado manual<br/>(Explorador)"]

    SUB --> SCAN --> CLAS --> ORG
    CLAS -. "subcarpeta vacía<br/>→ se borra (nunca la raíz)" .-> SUB
    ORG --> DEL
    SCAN --> DEL
    DEL -->|"MoverArchivo<br/>(anti-colisión)"| PAP
    PAP -->|"'Vaciar' (opcional)"| WIN
    PAP -->|"cuando el usuario quiera"| USER
```

**Tres decisiones de diseño visibles aquí:**
1. **El borrado es un movimiento más.** "Eliminar" reutiliza el mismo `MoverArchivo` de clasificar (con su regla anti-colisión); solo cambia el destino. La app **nunca** borra permanentemente — el usuario controla el cuándo, y "Vaciar" pasa por la Papelera de Windows (recuperable) como red de seguridad.
2. **La limpieza de vacías es cosmética y va al final.** Corre después de confirmar la BD (un rollback aún necesita la carpeta de origen) y dentro de un try/catch que jamás rompe la operación principal. Prioridades: primero la consistencia, después la estética.
3. **La configuración inválida se prohíbe, no se maneja.** Con escaneo recursivo, el organizado dentro del inbox sería un bucle de re-escaneo; en vez de llenar el código de casos especiales, `ConfiguracionService` simplemente rechaza guardarla así.

---

## 14. Cambios v1.5 — espacios de trabajo: la conexión deja de ser constante

*Sección agregada al implementar el PRD "Espacios de trabajo" (en `docs/prd/`). Aditiva.*

La novedad estructural de la v1.5: **la BD dejó de ser un dato fijo del arranque** y pasó a ser estado que cambia en caliente. Cada espacio es una biblioteca completa (BD + carpetas + usuario); un registro `espacios.json` decide cuál está activa y el `DbContext` resuelve su conexión **en cada petición**.

```mermaid
sequenceDiagram
    actor U as 👤 Usuario
    participant L as LoginPage
    participant E as EspaciosController<br/>(anónimo)
    participant R as EspacioRegistro<br/>(espacios.json)
    participant M as MigradorBd
    participant DB2 as trabajo.db
    participant A as AuthController

    U->>L: abre la app
    L->>E: GET /api/espacios
    E-->>L: [Personal ✓, Trabajo]
    U->>L: elige "Trabajo"
    L->>E: POST /espacios/activar
    E->>R: Activo = "Trabajo"
    E->>M: Migrate() + backfills sobre trabajo.db
    Note over R,DB2: desde aquí, CADA petición nueva<br/>abre trabajo.db (DbContext por request)
    U->>L: credenciales DE Trabajo
    L->>A: POST /auth/login
    A-->>U: JWT con claim espacio="Trabajo"
    Note over A: un token de Personal aquí → 401<br/>(OnTokenValidated compara el claim)
```

**Tres ideas para estudiar en este diagrama:**
1. **Elegir → activar → autenticar:** los endpoints de espacios son anónimos (el login los necesita antes del token), pero solo administran el registro; los datos siguen tras el JWT, ahora atado a su espacio por claim.
2. **Conexión por petición:** el `AddDbContext((sp, options) => ...)` convierte "qué BD uso" de constante en función — el cambio de biblioteca en caliente sale de ahí, sin tocar ningún servicio existente.
3. **Estado de aplicación vs. de negocio:** `espacios.json` no puede vivir en la BD (es quien la elige). La jerarquía completa quedó: disco = archivos, BD (por espacio) = metadatos, JSON de app = qué espacio está activo.

**Y una consecuencia sana de la arquitectura:** ningún servicio de negocio (clasificar, buscar, descargar…) cambió una sola línea — todos hablan con `IUnitOfWork`/`DbContext` scoped, y la conexión que hay detrás se volvió dinámica sin que se enteren. La inversión de dependencias pagando dividendos otra vez.

---

## 15. Cambios v1.10 — el renombrado que atravesó las cuatro capas

> A diferencia de v1.1–v1.5, esta versión **no agregó ninguna pieza**: cambió el
> nombre de todas. Lo interesante en términos de arquitectura es *qué reveló*.

### Lo que el renombrado hizo visible

Un cambio transversal es un buen test de acoplamiento: te obliga a recorrer cada
frontera y ver qué se sincroniza solo y qué no.

```mermaid
flowchart LR
    subgraph N["❌ NO se sincronizan solas (hay que migrarlas a mano)"]
        direction TB
        DB[("SQLite<br/>nombres de tabla y columna<br/>+ VALORES de enum como texto")]
        CFG["appsettings.json · espacios.json<br/>claves ↔ propiedades de Options"]
        TOK["JWT: claim 'workspace'<br/>localStorage: claves"]
    end
    subgraph S["✅ El compilador las cuida"]
        direction TB
        BE["Backend C#<br/>tipos, miembros, variables"]
        FE["Frontend TS<br/>tipos e imports"]
    end
    subgraph P["⚠️ Nadie las cuida"]
        direction TB
        JSON["Contrato JSON<br/>claves y valores"]
        TXT["Comentarios y textos de UI<br/>(dentro de strings)"]
    end

    BE -.->|"HasConversion&lt;string&gt;"| DB
    BE -.->|"Options binding<br/>por NOMBRE"| CFG
    BE -->|"serialización<br/>por NOMBRE"| JSON
    JSON --> FE
    BE -.-> TOK

    style S fill:#1b4332,color:#fff
    style N fill:#5c1a1a,color:#fff
    style P fill:#5c4317,color:#fff
```

**La lección de arquitectura:** las flechas punteadas son **acoplamientos por
nombre, no por tipo**. El compilador no las ve. Cada una fue un bug potencial:

| Frontera | Qué la une | Qué pasó en v1.10 |
|---|---|---|
| Código ↔ **BD** | `HasConversion<string>()` guarda el *nombre del miembro* del enum | 89 filas con `'Archivo'` habrían reventado al leerse |
| Código ↔ **appsettings** | El Options Pattern liga por *nombre de propiedad* | `Jwt.ExpiracionHoras` llevaba tiempo sin ligar con `ExpirationHours` y caía al default **en silencio** |
| Código ↔ **espacios.json** | Deserialización por *nombre de propiedad* | Si se arrancaba sin migrar el archivo, el registro caía al *seed* y **perdía el espacio "videos"** |
| Back ↔ **Front** | Serialización JSON por *nombre* | Contrato mitad español (`tipo`, `fase`, `disponible`) y valores (`"descargando"`, `"obtenida"`) |
| Código ↔ **token/localStorage** | Claves y claims por *nombre* | Renombrarlos invalida las sesiones abiertas (aceptado: un re-login) |

### Por qué el diseño ayudó

- **La política pura no se tocó.** `UrlNormalizer`, `TextNormalizer`,
  `HashtagExtractor` y `SupportedFormats` cambiaron de nombre y nada más: al no
  tener I/O ni estado, un renombrado no puede romperlas de forma sutil.
- **El puerto/adaptador aisló el daño.** Renombrar `MetadataStatus.Obtenida` →
  `Fetched` tocó exactamente dos archivos: la interfaz en Application y su
  implementación en Infrastructure. La regla de dependencias hizo el resto.
- **Lo que dolió fue lo que cruza una frontera *por nombre*, no por tipo.** Ese es
  el acoplamiento que ninguna arquitectura elimina: solo se puede documentar (y
  ahora está, en la tabla de arriba).

---

## 16. Cambios v1.11 — un decorador, y la extracción de lo que ya existía

*Sección agregada al implementar el PRD "Previsualización de links y layout del visor". Aditiva.*

La v1.11 no agregó capas ni migraciones. Lo arquitectónicamente interesante es
que **buena parte del trabajo fue mover código que ya existía**, no escribirlo.

```mermaid
flowchart TB
    subgraph Extraido["Extraído de clases viejas (misma lógica, nueva casa)"]
        CLS["YtDlpErrorClassifier<br/>(era privado en YtDlpDownloader, v1.2)"]
        OGR["OpenGraphReader<br/>(era privado en MetadataExtractor, v1.3)"]
    end
    subgraph Nuevo["Lo genuinamente nuevo"]
        MAP["LinkPreviewMapper<br/>(política pura: qué badge merece cada fallo)"]
        SVC["LinkPreviewService<br/>(caso de uso)"]
        FET["LinkPreviewFetcher<br/>(orquesta yt-dlp → Open Graph)"]
        CACHE["CachedLinkPreviewFetcher<br/>(DECORADOR)"]
    end
    DL["YtDlpDownloader (v1.2)"] --> CLS
    MX["MetadataExtractor (v1.3)"] --> OGR
    FET --> CLS
    FET --> OGR
    FET --> MAP
    CACHE -.envuelve.-> FET
    SVC --> CACHE
```

**El decorador es la pieza nueva de vocabulario.** `CachedLinkPreviewFetcher`
implementa `ILinkPreviewFetcher` **y** envuelve otro `ILinkPreviewFetcher`.
`LinkPreviewService` pide la interfaz y no sabe si la respuesta vino de la red o
de un diccionario en memoria. Consecuencia práctica: `LinkPreviewFetcher` no
tiene ni una línea de caché, y **quitar el caché es borrar una línea del
registro de DI** — no editar el servicio que consulta.

**Por qué extraer y no copiar.** La preview necesitaba dos cosas que ya
existían enterradas como métodos privados: la tabla de errores de yt-dlp
(v1.2) y el GET de meta-tags (v1.3). Copiarlas habría creado dos verdades que
divergen a la primera plataforma que cambie un mensaje. Al extraerlas, los
consumidores viejos siguen funcionando igual y el nuevo comparte la misma
tabla. Esto es lo que significa en la práctica la instrucción del PRD de
"reutilizar la infraestructura existente, NO reconstruir".

**Dónde encajó cada pieza** (las capas de siempre, sin excepciones):

| Capa | Qué se agregó |
|---|---|
| `Domain` | **nada** — no hubo entidad ni esquema nuevo |
| `Application` | `LinkPreviewMapper`, `YtDlpErrorClassifier` (puros), `ILinkPreviewFetcher`, `LinkPreviewService`, `LinkPreviewDto` |
| `Infrastructure` | `LinkPreviewFetcher`, `CachedLinkPreviewFetcher`, `OpenGraphReader` |
| `API` | un endpoint en `LinksController` |
| Frontend | `ItemHeaderBar`, `LinkPreviewPanel`, `useLinkPreview`, `linkPreviewService` |

**Que `Domain` quede vacío en esta tabla es la señal de que la decisión de no
persistir fue coherente:** un feature entero sin tocar el modelo de datos.

**La cancelación atraviesa las cuatro capas**, encadenada: el `AbortController`
del hook → el `CancellationToken` de la acción → el `CreateLinkedTokenSource`
del caso de uso (que le suma el timeout de 15 s) → el `Kill(entireProcessTree)`
del proceso yt-dlp. Cada capa agrega su motivo de corte sin conocer los otros.

---

## Resumen para estudiar

- **Tipo de arquitectura global:** monolito modular (un backend) + SPA desacoplada. **No** microservicios, y eso es lo correcto para una app local-first monousuario.
- **Backend:** Clean Architecture en 4 capas con dependencias hacia el núcleo e inversión de dependencias (interfaces adentro, implementaciones afuera).
- **Frontend:** arquitectura por features, con la misma idea de separar responsabilidades en capas pequeñas (Page → hook → service → apiClient).
- **Comunicación:** HTTP/JSON con DTOs, autenticación JWT sin estado (token en cada request vía interceptor), CORS para permitir el origen del frontend.
- **Hilo conductor de todo el diseño:** cada pieza tiene **una sola responsabilidad** y depende de **abstracciones**, no de detalles. Eso hace el sistema entendible, testeable y fácil de cambiar por partes.
