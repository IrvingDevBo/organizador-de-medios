# 📁 Organizador de Medios

[![CI](https://github.com/IrvingDevBo/organizador-de-medios/actions/workflows/ci.yml/badge.svg)](https://github.com/IrvingDevBo/organizador-de-medios/actions/workflows/ci.yml)

> 🇬🇧 English version: [README.en.md](README.en.md)

**Aplicación web local para ordenar los videos, imágenes y links que se acumulan en el celular** (sobre todo los que llegan por WhatsApp). Revisas una carpeta *inbox* elemento por elemento, eliges categoría, estrellas y una descripción con #hashtags, y la app **mueve el archivo a la carpeta de su categoría** y guarda los metadatos en SQLite.

La construí para mí y la uso de verdad: hoy organiza más de 15.000 elementos entre videos, imágenes y links. También es mi práctica de **trabajar con agentes de IA de forma disciplinada**: yo defino qué se construye, reviso y decido; el agente escribe el código bajo reglas escritas.

> © 2026 Irving Coronel. Todos los derechos reservados.
> Código publicado **solo como muestra de portafolio**: puedes leerlo y revisarlo, pero no copiarlo, redistribuirlo ni usarlo comercialmente sin permiso. Ver [`LICENSE`](LICENSE).

---

## Qué hace

- **Inbox de clasificación:** escanea tu carpeta (subcarpetas incluidas) y te muestra cada video, imagen o link con su visor. Un clic en la categoría y el archivo se mueve a su carpeta; con la *clasificación rápida*, un solo toque.
- **Links de WhatsApp:** pegas texto o importas el `.txt` exportado de un chat, y la app extrae las URLs. **Descarta los duplicados** aunque vengan con otra forma (`youtu.be/x` = `youtube.com/watch?v=x`, sin `utm_*`, sin `www.`).
- **Previsualización y descarga:** muestra título, miniatura y si el link sigue vivo sin abrirlo, y puede **descargar el video** y guardarlo ya clasificado (con [yt-dlp](https://github.com/yt-dlp/yt-dlp)).
- **Biblioteca con búsqueda:** filtra por categoría, estrellas, tipo y #etiquetas, con búsqueda en vivo que ignora los acentos ("salteñas" encuentra "Saltenas").
- **Dictado por voz** para las descripciones, y **espacios de trabajo**: varias bibliotecas independientes, cada una con su base de datos.
- **Nunca borra nada por su cuenta:** "Eliminar" mueve el archivo a una carpeta *Para eliminar* que tú vacías cuando quieras.

| Inbox: clasificar un link con su previsualización | Biblioteca: estrellas, descripción y etiquetas |
|---|---|
| ![Inbox mostrando la previsualización de un link de Wikipedia y los botones de categoría con emoji](docs/capturas/inbox.png) | ![Biblioteca con cuatro elementos clasificados, con estrellas y hashtags](docs/capturas/biblioteca.png) |

*Capturas con datos de ejemplo, en un espacio de trabajo aislado.*

## Cómo está construido

| | |
|---|---|
| **Backend** | .NET 8 · ASP.NET Core Web API · Clean Architecture (Domain → Application → Infrastructure → API) · EF Core + SQLite (7 migraciones) · JWT · FluentValidation · Swagger |
| **Frontend** | React 19 · TypeScript · Vite · Mantine · arquitectura por *features* (página → hook → servicio → cliente HTTP) |
| **Procesos externos** | yt-dlp y ffmpeg, invocados como procesos con argumentos escapados uno por uno |
| **Tests** | 54 tests unitarios (xUnit) sobre la política pura; CI en GitHub Actions |
| **Documentación** | bilingüe (español e inglés): [conceptos](CONCEPTOS.md) explicados en más de 40 secciones y [arquitectura](ARQUITECTURA.md) con 16 diagramas Mermaid |

Una regla de diseño atraviesa todo el backend: **la política pura va separada de la mecánica de entrada y salida.** `UrlNormalizer`, `HashtagExtractor`, `TextNormalizer`, `YtDlpErrorClassifier` y `LinkPreviewMapper` no tocan disco, red ni base de datos: reciben un valor y devuelven un veredicto. Por eso se pueden probar sin levantar nada, y es justo lo que cubren los tests.

## Problemas reales que resolví

Ninguno de estos apareció compilando: todos salieron al usar la app con datos reales.

**La app se bloqueaba a sí misma (v1.7).** Clasificar un video mientras se reproducía fallaba con "el archivo está en uso". Quien lo usaba era la propia app: el *stream* que alimenta al reproductor abría el archivo sin compartir el permiso de renombrado, y en Windows no se puede mover un archivo así. La solución fue abrir el stream con `FileShare.Delete`. Ahora el archivo se mueve a su carpeta y el video **sigue reproduciéndose sin cortarse**. → [`MediaController.cs`](backend/MediaOrganizer.API/Controllers/MediaController.cs)

**Escribir era lento con 2.000 elementos (v1.6).** Cada tecla en la descripción redibujaba un botón por cada elemento del inbox: unos 2.000. Con los 5 elementos de prueba no se notaba. Lo resolví con `React.memo` y dibujando solo los ~25 botones cercanos: el DOM bajó de ~2.040 botones a 22, y cada tecla, a ~12 ms (por debajo de los 16 ms de un cuadro de pantalla). → [`InboxPage.tsx`](frontend/src/features/inbox/InboxPage.tsx)

**Pasar todo a inglés sin perder un solo dato (v1.10).** Al renombrar tablas y columnas, EF Core genera migraciones que **borran la tabla y la crean de nuevo**, y con ella los datos. Las escribí a mano con `RenameTable` y `RenameColumn`, y las probé primero en una copia de la base. Los enums se guardan como texto, así que renombrar un valor del enum también era una migración de datos. → [`RenombradoEsquemaIngles.cs`](backend/MediaOrganizer.Infrastructure/Migrations/20260716181758_RenombradoEsquemaIngles.cs)

**Facebook respondía "200 OK" para decir "no puedes verlo" (v1.11).** Para saber si un link sigue vivo, el código HTTP no alcanzaba: Facebook devuelve 200 con su pantalla de inicio de sesión. La app mostraba "✅ Disponible" justo encima de "Inicia sesión para verlo". Lo resolví con una heurística sobre el título de la página, que exige además un título corto para no confundir un artículo sobre "cómo iniciar sesión". → [`LinkPreviewMapper.cs`](backend/MediaOrganizer.Application/Common/LinkPreviewMapper.cs)

**El mismo link escrito de cinco formas (v1.2).** `youtu.be/x`, `youtube.com/watch?v=x&utm_source=whatsapp`, `m.youtube.com/...`: son el mismo video. Una función pura normaliza la URL (host, parámetros de rastreo, orden de parámetros) y un índice `UNIQUE` en la base impide los duplicados. → [`UrlNormalizer.cs`](backend/MediaOrganizer.Domain/Common/UrlNormalizer.cs)

## Cómo trabajo con agentes de IA

Construí la app con Claude Code, pero no improvisando. Cada versión sigue el mismo flujo, documentado en [`METODOLOGIA-PROYECTOS.md`](METODOLOGIA-PROYECTOS.md) y [`CLAUDE.md`](CLAUDE.md):

1. **Especificar.** Cada funcionalidad empieza como un PRD ([`docs/prd/`](docs/prd/)) con requisitos numerados. Las dudas que cambian el alcance se preguntan antes; no se asumen.
2. **Pedir autorización.** El agente se detiene antes de agregar una librería, cambiar el alcance o tocar mi máquina, y propone una opción concreta con su justificación.
3. **Construir y verificar ejecutando.** No basta con que compile: la API se prueba por HTTP y la app en el navegador. Todos los bugs registrados aparecieron así, y quedaron explicados en [`COMANDOS.md`](COMANDOS.md).
4. **Documentar.** Primero se reescribe la foto del sistema ([`ESTADO-DEL-SISTEMA.md`](ESTADO-DEL-SISTEMA.md)); después se agregan las novedades, los conceptos y los diagramas.

Los datos son reales, así que hay reglas que no se negocian: respaldar antes de cualquier migración, probar las migraciones en una copia, y no borrar ni sobrescribir nunca archivos del usuario. `CLAUDE.md` también guarda las "trampas ya pagadas": errores que costaron caro una vez y no se repiten.

**Lo que este proyecto no tiene, y por qué.** La mayor parte se construyó en julio de 2026 con PRDs y verificación manual, antes de que adoptara un flujo con *specs*, TDD y subagentes en mi otro proyecto, [Chunker](https://github.com/IrvingDevBo/chunker-sistema-de-estudio). Por eso aquí los tests no guiaron el desarrollo: se agregaron al publicar y cubren solo la política pura. Los dos proyectos juntos muestran esa evolución.

## Evolución del proyecto

**1–6 de julio de 2026 · La idea y la base.** Nace de un problema concreto: cientos de videos y links guardados en WhatsApp, imposibles de encontrar. Se decide la arquitectura (app web local, carpetas físicas más una base de datos, un inbox) y se escriben los PRD de la base. La primera migración de la base de datos es del 5 de julio.

**Julio de 2026 · Una versión por funcionalidad (v1.1 → v1.9).** Descripciones con dictado y hashtags, búsqueda sin acentos, convertir un link en video, deduplicación de links, descarga directa, fecha de publicación, escaneo recursivo, papelera propia, espacios de trabajo, categorías con emoji y clasificación rápida. También dos *fixes* encontrados usándola con datos reales (ver [Problemas reales que resolví](#problemas-reales-que-resolví)).

**16–17 de julio de 2026 · Todo el código a inglés (v1.10).** El código, el esquema de la base y el contrato HTTP pasaron del español al inglés **sin perder datos**: las migraciones se escribieron a mano con `RenameTable` y `RenameColumn`, porque las generadas por EF borraban y recreaban las tablas. La interfaz y los comentarios siguen en español.

**Noviembre de 2026 · Previsualización de links (v1.11).** Saber si un link sigue vivo sin abrirlo. Usándola apareció el caso de Facebook respondiendo `200 OK` con su pantalla de inicio de sesión.

**Diciembre de 2026 · Publicación.** Antes de hacer público el repositorio se agregaron los tests y el CI, la clave JWT pasó a *user secrets*, se actualizaron las dependencias con vulnerabilidades conocidas y se revisó la seguridad del código (ver abajo).

### Decisiones propias

- **El archivo se mueve de verdad.** Las carpetas siguen sirviendo sin la app: si mañana no la uso, todo queda ordenado en el disco.
- **Nunca borrar permanentemente.** Eliminar es mover a *Para eliminar*; vaciarla es una decisión del usuario.
- **Ante la duda, no opinar.** Si la app no sabe con certeza si un link está muerto, muestra ❓ en vez de ⛔. Un falso "muerto" haría que borres un link bueno.
- **Local y simple:** un archivo SQLite por espacio de trabajo, en tu computadora, sin nube.

## Por dónde mirar

- [`backend/MediaOrganizer.Domain/Common/`](backend/MediaOrganizer.Domain/Common/) y [`backend/MediaOrganizer.Application/Common/`](backend/MediaOrganizer.Application/Common/): la política pura.
- [`backend/MediaOrganizer.Tests/`](backend/MediaOrganizer.Tests/): sus tests.
- [`backend/MediaOrganizer.Infrastructure/Migrations/`](backend/MediaOrganizer.Infrastructure/Migrations/): incluida la migración del renombrado, escrita a mano.
- [`frontend/src/features/`](frontend/src/features/): una carpeta por funcionalidad.
- [`CONCEPTOS.md`](CONCEPTOS.md) y [`ARQUITECTURA.md`](ARQUITECTURA.md): cada decisión técnica, explicada.
- [`GUIA-TECNICA.md`](GUIA-TECNICA.md): instalación completa, uso, API y novedades de cada versión.

## Cómo correrlo

Requisitos: **Windows 10/11** (la app usa la papelera y el Explorador de Windows), **.NET 8 SDK o superior** y **Node.js 20+**. La base de datos es SQLite y se crea sola.

```powershell
# Backend (http://localhost:5058, Swagger en /swagger)
cd backend\MediaOrganizer.API
dotnet user-secrets set "Jwt:Key" "<una clave aleatoria de 32+ caracteres>"
dotnet run

# Frontend (http://localhost:5173), en otra terminal
cd frontend
npm install
npm run dev

# Tests
dotnet test backend\MediaOrganizer.slnx
```

La clave JWT de `appsettings.json` es un valor de ejemplo: sin la tuya, la app arranca igual pero avisa en el log. La descarga y la previsualización de links necesitan `yt-dlp.exe` y `ffmpeg.exe` en una carpeta `tools\`; los pasos están en la [guía técnica](GUIA-TECNICA.md#2-instalación).

## Seguridad y límites conocidos

Es una app **local**: escucha solo en `localhost` y está pensada para una persona en su propia computadora.

- Antes de publicarla se revisó el código que toca disco y procesos. Se corrigieron dos puntos: los argumentos de yt-dlp ahora van separados uno por uno (una URL con comillas podía colar opciones como `--exec`), y una categoría ya no puede llamarse `..` (su carpeta habría apuntado fuera de la carpeta organizada).
- **Límites aceptados, a propósito:** el registro de usuarios está abierto y los datos no se separan por usuario dentro de un espacio de trabajo; los endpoints de espacios de trabajo no exigen sesión, porque el login los necesita antes de que exista un token. Para exponer la app en una red habría que cambiar eso primero.
- La descarga de videos es para **uso personal**: respeta los términos de cada plataforma y los derechos de autor del contenido.

## Créditos

- [yt-dlp](https://github.com/yt-dlp/yt-dlp) y [FFmpeg](https://ffmpeg.org/) hacen la descarga y la previsualización. No se distribuyen con este repositorio.
- [Mantine](https://mantine.dev/) para la interfaz.

El Organizador de Medios es un proyecto personal e independiente. No está afiliado a WhatsApp, YouTube, Facebook ni a ninguna otra plataforma.

## Sobre este repositorio

En desarrollo desde julio de 2026. El historial de Git empieza el 16 de julio de 2026 con una foto de la versión 1.9 (todo lo anterior entra en ese primer commit); desde ahí se registra cada cambio. Publicado en diciembre de 2026 como portafolio, **conservando el historial completo de commits**. Antes de publicarlo se eliminaron del historial una clave de configuración local y el correo personal del autor.

La documentación del proyecto está en español y en inglés; el código, en inglés; la interfaz, en español.
