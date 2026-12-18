# 🖥️ COMANDOS.md — Todos los comandos usados para construir la app

Este documento recorre, **en el mismo orden en que se ejecutaron**, los comandos de terminal (PowerShell / CLI) que se usaron para crear el proyecto desde cero. Para cada uno explica: **qué hace**, **qué significa cada parte** y **por qué iba en ese momento**.

Incluye a propósito algunos comandos que **fallaron**, porque el error y su corrección enseñan tanto como el comando correcto.

> **Cómo leerlo.** Los bloques con `>` al inicio de una línea de explicación desglosan la sintaxis. Si solo quieres la receta final funcionando, salta a la [tabla resumen](#tabla-resumen-de-comandos) y a [comandos del día a día](#comandos-del-día-a-día).
>
> 🔤 **Aviso v1.10.** Este documento es un **registro histórico**: los `curl` de las fases 0–13 usan las rutas **de su época** (`api/categorias`, `api/descargas`…) porque son las que realmente se ejecutaron. Desde v1.10 las rutas están en inglés (`api/categories`, `api/downloads`…). La tabla de equivalencias está en la [GUIA-TECNICA](GUIA-TECNICA.md#novedades-v110--renombrado-es--en), y los comandos actualizados en la [Fase 14](#fase-14--v110-renombrado-es--en).
>
> 🇬🇧 English version: [COMANDOS.en.md](COMANDOS.en.md)

---

## Índice

- [Fase 0 — Verificar el entorno](#fase-0--verificar-el-entorno)
- [Fase 1 — Crear la estructura del backend](#fase-1--crear-la-estructura-del-backend-clean-architecture)
- [Fase 2 — Compilar el backend](#fase-2--compilar-el-backend)
- [Fase 3 — Base de datos y migraciones (EF Core)](#fase-3--base-de-datos-y-migraciones-ef-core)
- [Fase 4 — Ejecutar y probar el backend](#fase-4--ejecutar-y-probar-el-backend)
- [Fase 5 — Crear el frontend (Vite + React)](#fase-5--crear-el-frontend-vite--react)
- [Fase 6 — Compilar el frontend](#fase-6--compilar-el-frontend)
- [Fase 7 — Agregar Mantine (rediseño)](#fase-7--agregar-mantine-rediseño)
- [🆕 Fase 8 — Features v1.1 (descripción, búsqueda, link→video)](#fase-8--features-v11-descripción-búsqueda-linkvideo)
- [🆕 Fase 9 — Features v1.2 (duplicados, descarga directa)](#fase-9--features-v12-duplicados-descarga-directa)
- [🆕 Fase 10 — Feature v1.3 (fecha de publicación)](#fase-10--feature-v13-fecha-de-publicación)
- [🆕 Fase 11 — Feature v1.4 (inbox recursivo, papelera propia)](#fase-11--feature-v14-inbox-recursivo-papelera-propia)
- [🆕 Fase 12 — Feature v1.5 (espacios de trabajo)](#fase-12--feature-v15-espacios-de-trabajo)
- [🆕 Fase 13 — Feature v1.8 (categorías-icono y clasificación rápida)](#fase-13--feature-v18-categorías-icono-y-clasificación-rápida)
- [🔤 Fase 14 — v1.10 renombrado ES → EN](#fase-14--v110-renombrado-es--en)
- [🆕 Fase 15 — v1.11 previsualización de links y layout del visor](#fase-15--v111-previsualización-de-links-y-layout-del-visor)
- [🌐 Fase 16 — Preparación para publicar (portafolio)](#fase-16--preparación-para-publicar-portafolio)
- [Comandos de utilidad y limpieza](#comandos-de-utilidad-y-limpieza)
- [Tabla resumen de comandos](#tabla-resumen-de-comandos)
- [Comandos del día a día](#comandos-del-día-a-día)

---

## Fase 0 — Verificar el entorno

**Por qué primero:** antes de generar nada hay que saber qué herramientas y versiones hay instaladas. La versión del SDK de .NET decide qué plantillas y `TargetFramework` están disponibles; sin Node/npm no se puede construir el frontend.

```powershell
dotnet --version; node --version; npm --version; Get-ChildItem D:\Organizador
```

> - `dotnet --version` → imprime la versión del **SDK de .NET** activo (dio `10.0.203`).
> - `node --version` / `npm --version` → versiones de Node.js y de npm (su gestor de paquetes).
> - `;` en PowerShell **encadena comandos**: ejecuta uno tras otro en la misma línea, sin importar si el anterior falló (a diferencia de `&&`, que en PowerShell clásico no existe).
> - `Get-ChildItem` es el `ls`/`dir` de PowerShell: lista el contenido de una carpeta (aquí, para ver si `D:\Organizador` ya tenía algo).

```powershell
dotnet --list-runtimes; dotnet --list-sdks
```

> - `--list-runtimes` → lista los **runtimes** instalados (lo que *ejecuta* las apps ya compiladas).
> - `--list-sdks` → lista los **SDKs** (lo que *compila* y trae las herramientas).
> - **Hallazgo clave:** había runtime `.NET 10` pero **no** `.NET 8`. Eso obligó después a usar `<RollForward>LatestMajor</RollForward>` en los `.csproj` (para que un binario de .NET 8 corra sobre el runtime 10) y la variable `DOTNET_ROLL_FORWARD` para la herramienta EF. Detectar esto aquí evitó errores más adelante.

---

## Fase 1 — Crear la estructura del backend (Clean Architecture)

**Por qué en este orden:** primero la **solución** (el contenedor), luego los **proyectos** (las 4 capas), luego **enlazarlos** y **restaurar** paquetes. No se puede compilar hasta que todo esté enlazado.

### 1.1 Crear la solución y (intento fallido) los proyectos

```powershell
dotnet new sln -n MediaOrganizer
dotnet new classlib -n MediaOrganizer.Domain -f net8.0
dotnet new webapi -n MediaOrganizer.API -f net8.0 --use-controllers
```

> - `dotnet new sln` → crea un archivo de **solución** (`.sln`/`.slnx`): un índice que agrupa varios proyectos para compilarlos juntos.
>   - `-n MediaOrganizer` → *name*, el nombre del archivo.
> - `dotnet new classlib` → crea una **biblioteca de clases** (un proyecto sin punto de entrada; produce un `.dll` reutilizable). Se usó para Domain, Application e Infrastructure.
> - `dotnet new webapi` → crea un proyecto de **API web** de ASP.NET Core (sí tiene punto de entrada; es el que se ejecuta).
>   - `--use-controllers` → usa el estilo de **controladores MVC** (clases con `[HttpGet]`, etc.) en vez de "minimal APIs". El PRD pedía controladores.
>   - `-f net8.0` → *framework*: fija el `TargetFramework`.
>
> **Por qué falló:** el SDK instalado (10) **ya no ofrece la plantilla para `net8.0`** (`"net8.0" no es un valor válido para -f`). Las plantillas `dotnet new` solo generan para las versiones que el SDK conoce.
>
> **La corrección** no fue pelear con la plantilla, sino **crear las carpetas a mano y escribir los `.csproj` yo mismo** fijando `<TargetFramework>net8.0</TargetFramework>` dentro del archivo. El `.csproj` es solo XML: se puede escribir directamente, sin plantilla.

### 1.2 Crear las carpetas de los proyectos manualmente

```powershell
'MediaOrganizer.Domain','MediaOrganizer.Application','MediaOrganizer.Infrastructure','MediaOrganizer.API' | ForEach-Object { New-Item -ItemType Directory -Force $_ | Out-Null }
```

> - `'a','b',...` → un **array** de strings (los nombres de las 4 carpetas).
> - `|` (pipe) → pasa cada elemento del array al siguiente comando.
> - `ForEach-Object { ... }` → ejecuta el bloque **una vez por cada elemento**; `$_` es "el elemento actual".
> - `New-Item -ItemType Directory -Force $_` → crea la carpeta con ese nombre. `-Force` hace que no falle si ya existe (equivale al `-p` de `mkdir -p`).
> - `| Out-Null` → **descarta la salida** (New-Item imprime el objeto creado; no queríamos ese ruido en pantalla).

*(Después de esto se escribieron los archivos `.csproj` de cada capa y el código fuente, usando el editor, no la terminal.)*

### 1.3 Enlazar los proyectos a la solución y restaurar paquetes

```powershell
dotnet sln add MediaOrganizer.Domain MediaOrganizer.Application MediaOrganizer.Infrastructure MediaOrganizer.API
dotnet restore
```

> - `dotnet sln add <proyectos>` → **registra** cada proyecto en la solución, para que `dotnet build`/`restore` los procese juntos y respete el orden de dependencias entre capas.
> - `dotnet restore` → lee cada `.csproj`, **descarga desde NuGet** todos los paquetes declarados (`<PackageReference>`: EF Core, JWT, FluentValidation…) y resuelve las referencias entre proyectos. Sin restore no hay con qué compilar.
> - **Por qué aquí:** restore va después de tener los `.csproj` escritos y enlazados, porque restore necesita saber qué paquetes pide cada proyecto.

---

## Fase 2 — Compilar el backend

**Por qué:** compilar es la primera prueba real de que el código y las dependencias encajan. Se compiló apenas estuvo escrito el backend, para detectar errores temprano.

```powershell
dotnet build
```

> - `dotnet build` → **compila** toda la solución (todas las capas en orden de dependencia) y produce los `.dll`. Incluye un `restore` implícito.
> - **Primer intento:** falló con `error CS1061: ... AddValidatorsFromAssembly`. Faltaba un paquete NuGet (`FluentValidation.DependencyInjectionExtensions`). Se agregó al `.csproj` y se recompiló.
> - **Segundo intento:** `Compilación correcta. 0 Errores`. El ciclo *compilar → leer el error → corregir → recompilar* es el flujo normal de desarrollo.

Variante usada para acortar la salida en pantalla:

```powershell
dotnet build 2>&1 | Select-Object -Last 12
```

> - `2>&1` → **redirige** el flujo de errores (2) al de salida estándar (1), para que ambos se puedan filtrar juntos.
> - `| Select-Object -Last 12` → se queda con las **últimas 12 líneas** (el resumen de la compilación), ocultando el detalle largo. Es el equivalente de `| tail -n 12`.

---

## Fase 3 — Base de datos y migraciones (EF Core)

**Por qué aquí:** ya con las entidades y el `DbContext` escritos, hay que generar el esquema SQL. Con **Code First**, ese esquema nace de una *migración* generada por la herramienta `dotnet-ef`.

### 3.1 Instalar la herramienta dotnet-ef como herramienta local

```powershell
dotnet new tool-manifest --force
dotnet tool install dotnet-ef --version 8.0.11
```

> - `dotnet new tool-manifest` → crea `dotnet-tools.json`, un archivo que registra **herramientas de línea de comandos por proyecto** (no globales). Así, quien clone el repo instala la misma versión con `dotnet tool restore`.
>   - `--force` → sobrescribe si ya existía.
> - `dotnet tool install dotnet-ef` → instala **EF Core Tools**, que aporta los comandos `dotnet ef ...` (crear migraciones, actualizar la BD).
>   - `--version 8.0.11` → se fija la versión **8** a propósito, para que coincida con los paquetes de EF Core 8 del proyecto (mezclar la herramienta 10 con paquetes 8 puede dar problemas).

### 3.2 Generar la primera migración

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add InitialCreate --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
```

> - `$env:DOTNET_ROLL_FORWARD='LatestMajor'` → define una **variable de entorno** para esta sesión de PowerShell. `RollForward=LatestMajor` autoriza a que la herramienta (compilada para .NET 8) **corra sobre el runtime .NET 10** instalado. Sin esto, `dotnet ef` no arrancaba.
>   - En PowerShell las variables de entorno se leen/escriben con el prefijo `$env:`.
> - `dotnet ef migrations add InitialCreate` → genera una **migración** llamada `InitialCreate`: código C# que describe cómo crear las tablas a partir de las entidades y el `DbContext`.
> - `--project MediaOrganizer.Infrastructure` → dónde **vive el `DbContext`** y dónde se guardará la carpeta `Migrations/`.
> - `--startup-project MediaOrganizer.API` → el proyecto **que arranca** (tiene la cadena de conexión y la configuración de DI). EF necesita ambos: uno tiene el modelo, el otro sabe cómo construirlo.
>
> **Primer intento:** falló con `Your startup project 'MediaOrganizer.API' doesn't reference Microsoft.EntityFrameworkCore.Design`. La herramienta EF necesita ese paquete **también en el proyecto de arranque**. Se agregó `Microsoft.EntityFrameworkCore.Design` al `.csproj` de la API y el segundo intento generó la migración (`Done.`).
>
> La migración **no** toca la base de datos todavía: solo escribe el "plano". La BD real se crea al aplicar la migración, lo que aquí ocurre automáticamente al arrancar la API (`db.Database.Migrate()` en `Program.cs`).

Comando equivalente para aplicar migraciones a mano (documentado en la GUIA-TECNICA, no fue necesario ejecutarlo porque la app lo hace sola):

```powershell
dotnet ef database update --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
```

> - `database update` → **aplica** las migraciones pendientes: crea/actualiza el archivo `organizador.db` con las tablas.

---

## Fase 4 — Ejecutar y probar el backend

**Por qué:** verificar de punta a punta (registro → login → mover un archivo real) antes de tocar el frontend. Si la API no funciona, el frontend tampoco lo hará.

```powershell
dotnet run --no-build
```

> - `dotnet run` → **compila y ejecuta** el proyecto de arranque; levanta el servidor web en `http://localhost:5058`.
> - `--no-build` → **omite recompilar** porque justo antes ya se había hecho `dotnet build`. Ahorra tiempo.
> - Se lanzó en **segundo plano** (background) para que la terminal quedara libre y poder mandarle peticiones de prueba mientras corría.

Las pruebas de la API se hicieron con **`curl`** (cliente HTTP de línea de comandos). Ejemplos representativos:

```bash
# Registrarse y obtener un token JWT
curl -s -X POST http://localhost:5058/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"ejemplo@test.local","password":"contrasena-de-ejemplo"}'

# Guardar el token en una variable y usarlo en un endpoint protegido
TOKEN=$(curl -s -X POST http://localhost:5058/api/auth/login ... | sed -E 's/.*"token":"([^"]+)".*/\1/')
curl -s -H "Authorization: Bearer $TOKEN" http://localhost:5058/api/categorias
```

> - `curl` → hace peticiones HTTP desde la terminal.
>   - `-s` → *silent*, sin la barra de progreso.
>   - `-X POST` → el **método** HTTP (POST para crear).
>   - `-H "..."` → agrega una **cabecera** (aquí, el tipo de contenido y el token de autorización).
>   - `-d '{...}'` → el **cuerpo** de la petición (los datos JSON).
> - `TOKEN=$(...)` → guarda la salida de un comando en una **variable** (sintaxis de Bash, no PowerShell).
> - `sed -E 's/.../.../'` → extrae el token del JSON con una expresión regular.
> - Con esto se comprobó: 401 sin token, 400 con datos inválidos, y el flujo completo de clasificar/mover un archivo real.

---

## Fase 5 — Crear el frontend (Vite + React)

**Por qué en este orden:** el backend ya probado; ahora la interfaz. Se usó **Vite**, una herramienta que genera y sirve proyectos de frontend modernos muy rápido.

```powershell
npm create vite@latest frontend -- --template react-ts
```

> - `npm create vite@latest` → descarga y ejecuta el **generador de proyectos** de Vite (su última versión).
> - `frontend` → nombre de la carpeta a crear.
> - `--` → separador: todo lo que sigue son argumentos **para Vite**, no para npm.
> - `--template react-ts` → usa la plantilla **React + TypeScript**.

```powershell
npm install
npm install axios react-router-dom
```

> - `npm install` (sin argumentos) → lee `package.json` e **instala todas las dependencias** en `node_modules/`. Obligatorio tras generar el proyecto.
> - `npm install axios react-router-dom` → agrega **dos librerías** al proyecto y las guarda en `package.json`:
>   - `axios` → cliente HTTP para hablar con la API (con interceptores para el JWT).
>   - `react-router-dom` → enrutamiento y rutas protegidas.
> - **Por qué dos comandos:** el primero instala lo que ya traía la plantilla; el segundo añade las librerías nuevas que el proyecto necesita.

```powershell
Remove-Item src\App.tsx, src\main.tsx, src\index.css, src\App.css, src\assets\react.svg -Force -ErrorAction SilentlyContinue
```

> - `Remove-Item` → borra archivos (el `rm` de PowerShell). Se quitaron los archivos de ejemplo de la plantilla para reemplazarlos por los propios.
>   - `-Force` → borra sin preguntar.
>   - `-ErrorAction SilentlyContinue` → **si algún archivo no existe, no lanza error** y sigue. Útil cuando no sabes con certeza qué archivos trae la plantilla.

---

## Fase 6 — Compilar el frontend

**Por qué:** igual que en el backend, compilar valida que TypeScript y los componentes encajen antes de abrir el navegador.

```powershell
npx tsc -b
npm run build
```

> - `npx tsc -b` → ejecuta el **compilador de TypeScript** en modo *build* (`-b`), que revisa los tipos de todo el proyecto. `npx` corre una herramienta instalada localmente sin tener que instalarla global.
> - `npm run build` → ejecuta el script `build` definido en `package.json` (que hace `tsc -b && vite build`): revisa tipos **y** genera la versión optimizada para producción en `dist/`.
> - **Primer intento falló** con `error TS2783: 'categoriaId' is specified more than once` — un objeto con una propiedad repetida. Se corrigió el código y el segundo `npm run build` terminó con `✓ built`.
> - Para el día a día se usa `npm run dev` (servidor de desarrollo con recarga en caliente), no `build`. El `build` fue solo para **verificar** que todo compila.

---

## Fase 7 — Agregar Mantine (rediseño)

**Por qué después:** la app ya funcionaba completa; Mantine fue una mejora **visual** posterior, a pedido. Primero se instala la librería y su configuración, luego se reescriben las pantallas, luego se recompila.

```powershell
npm install @mantine/core@^8 @mantine/hooks@^8 @mantine/notifications@^8
npm install -D postcss postcss-preset-mantine postcss-simple-vars
```

> - Primer comando → instala los **paquetes de Mantine** (componentes, hooks y notificaciones).
>   - `@mantine/core@^8` → el `@8` fija la **versión mayor 8** (la primera compatible con React 19). El `^` permite actualizaciones menores (8.x) pero no saltar a 9.
> - Segundo comando → instala las herramientas de **PostCSS** que Mantine requiere para procesar sus estilos.
>   - `-D` (= `--save-dev`) → las guarda como **dependencias de desarrollo**: se usan para *construir* la app, pero no forman parte del producto final que corre en el navegador. (axios o react van sin `-D` porque sí se ejecutan en el navegador.)

```powershell
(Get-Content node_modules\@mantine\core\package.json | ConvertFrom-Json).version
```

> - Comando de verificación: confirma **qué versión exacta** de Mantine quedó instalada (dio `8.3.18`).
> - `Get-Content` → lee el archivo (el `cat` de PowerShell).
> - `| ConvertFrom-Json` → convierte el texto JSON en un **objeto** de PowerShell.
> - `(...).version` → accede a la propiedad `version` de ese objeto. Es más robusto que buscar texto a mano.

```powershell
npm run build
```

> - Se volvió a compilar tras reescribir las pantallas con Mantine. Falló una vez por un `import` sin usar (`error TS6133: 'Anchor' is declared but never read`) — TypeScript es estricto con imports muertos. Se quitó el import y compiló.

```powershell
dotnet build MediaOrganizer.API
```

> - Al final se recompiló **solo el proyecto de la API** (nombrándolo explícitamente en vez de toda la solución) tras un arreglo en el backend. Compilar un solo proyecto es más rápido cuando sabes que el cambio fue local.

---

## Fase 8 — Features v1.1 (descripción, búsqueda, link→video)

**Contexto (por qué esta fase existe):** en julio 2026 se implementaron tres PRDs nuevos (en `docs/prd/`). Lo notable es lo que **NO** hizo falta: ni un solo `npm install` ni `dotnet add package` — el dictado usa la Web Speech API nativa del navegador y la subida de video usa multipart estándar. Los únicos comandos nuevos fueron de base de datos y verificación.

### 8.1 La migración de los features

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add DescripcionEtiquetasYConversionLinks --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
```

> - Misma mecánica de la Fase 3, nuevo nombre: esta migración agrega las columnas `Descripcion`/`DescripcionNormalizada`/`NombreNormalizado`/`UrlOrigen` a Items y crea las tablas `Etiquetas`, `ItemEtiquetas`, `CamposCategoria` e `ItemValoresCampo`.
> - **Trampa repetida (y lección):** después de `migrations add` hay que **volver a compilar** antes de `dotnet run --no-build`. La migración se genera como código C# *después* de la compilación que hace `dotnet ef`; si arrancas con el binario viejo, `Database.Migrate()` no la ve y la app falla con `table Items has no column named Descripcion`. Nos pasó en la v1.0 y otra vez aquí: `migrations add` → `dotnet build` → `dotnet run`.

### 8.2 Probar una subida multipart con curl

```bash
curl -X POST "http://localhost:5058/api/items/123/convertir-a-video" \
  -H "Authorization: Bearer $TOKEN" \
  -F "archivo=@C:/ruta/al/video.mp4;type=video/mp4" \
  -F "categoriaId=1" -F "estrellas=4" \
  -F "descripcion=video de prueba #receta"
```

> - `-F` (*form*) → arma una petición **multipart/form-data**: cada `-F` es un campo del formulario; `@ruta` adjunta el CONTENIDO de un archivo; `;type=...` fija su content-type.
> - **Trampas de Windows que encontramos:** (1) curl.exe es un binario nativo → dentro de `-F` la ruta debe ir estilo Windows (`C:/...`), no estilo git-bash (`/c/...`), porque ahí bash no la traduce (falla con `curl: (26)`); (2) nombres de archivo con `ñ`/espacios pueden fallar en `-F` — para probar, mejor nombres simples; (3) JSON con acentos pegado en la terminal puede viajar mal codificado — escribirlo a un archivo y usar `--data @archivo` lo evita.

### 8.3 Arreglo puntual de datos con Node + SQLite embebido

```bash
node -e "
const { DatabaseSync } = require('node:sqlite');
const db = new DatabaseSync('D:/Organizador/backend/MediaOrganizer.API/organizador.db');
console.log(db.prepare('SELECT Id, Estado FROM Items WHERE Id = 5').get());
db.close();
"
```

> - `node -e "..."` → ejecuta JavaScript directo desde la terminal, sin crear un archivo.
> - `node:sqlite` → módulo **incluido en Node 22+**: permite abrir la BD de la app sin instalar nada.
> - **Por qué se usó:** durante las pruebas clasifiqué por error un item REAL (asumí su id sin verificarlo). Con la API no había endpoint para "des-clasificar", así que se corrigió con un UPDATE directo, **con la API detenida** para no pisar la BD en caliente. Doble lección: (1) verificar ids antes de operar sobre datos, (2) saber tocar la BD a mano es el último recurso, no el flujo normal.

---

## Fase 9 — Features v1.2 (duplicados, descarga directa)

**Contexto:** los PRDs de links duplicados y descarga directa (julio 2026). La particularidad de esta fase: el segundo feature depende de **ejecutables externos** (yt-dlp y ffmpeg), y se decidió (consultado) instalarlos **dentro del proyecto** en `tools/` en lugar de en el sistema.

### 9.1 Verificar si una herramienta está instalada

```powershell
$yt = Get-Command yt-dlp -ErrorAction SilentlyContinue
if ($yt) { yt-dlp --version } else { 'NO INSTALADO' }
```

> - `Get-Command <nombre>` → busca un ejecutable en el PATH (el equivalente de `which` en Linux). Devuelve `$null` si no existe — por eso el `-ErrorAction SilentlyContinue`.
> - **Por qué primero:** antes de descargar nada, saber qué hay. No estaban → se pidió autorización para instalarlos (modificar el sistema o el proyecto siempre se consulta).

### 9.2 Descargar los binarios a la carpeta del proyecto

```powershell
New-Item -ItemType Directory -Force D:\Organizador\tools | Out-Null
$ProgressPreference = 'SilentlyContinue'
Invoke-WebRequest "https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe" -OutFile "D:\Organizador\tools\yt-dlp.exe"
Invoke-WebRequest "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip" -OutFile "$env:TEMP\ffmpeg.zip"
Expand-Archive "$env:TEMP\ffmpeg.zip" "$env:TEMP\ffmpeg-extract" -Force
```

> - `Invoke-WebRequest -OutFile` → descarga un archivo desde una URL (el `curl -o`/`wget` de PowerShell).
> - `$ProgressPreference = 'SilentlyContinue'` → apaga la barra de progreso de PowerShell; sin esto, `Invoke-WebRequest` es **muchísimo** más lento en descargas grandes (dibuja la barra por cada bloque).
> - `Expand-Archive` → descomprime un .zip. ffmpeg se distribuye como zip con carpetas; después se copian solo `ffmpeg.exe` y `ffprobe.exe` con `Copy-Item` y se borra el resto.
> - **Por qué a `tools/` y no `winget install`:** reversible (borrar la carpeta), sin tocar PATH ni registro, y el proyecto queda autocontenido. Actualizar yt-dlp = repetir la primera descarga.

### 9.3 Probar yt-dlp a mano (útil para diagnosticar)

```powershell
cd D:\Organizador\tools
.\yt-dlp.exe --newline --no-playlist -f "bv*[height<=1080]+ba/b" --merge-output-format mp4 "https://..."
```

> - `--newline` → cada avance en una línea nueva (así el backend puede parsear el progreso).
> - `-f "bv*[height<=1080]+ba/b"` → *formato*: mejor video hasta 1080p + mejor audio, o el mejor combinado como respaldo.
> - `--merge-output-format mp4` → si video y audio vienen separados, ffmpeg los une en un mp4.
> - **Para diagnosticar:** si la app dice "no fue posible descargar", correr yt-dlp a mano contra esa URL muestra el error crudo (ej. `ERROR: Unsupported URL` = la página no tiene video).

### 9.4 La migración de la fase

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add UrlNormalizadaDuplicados --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
dotnet build MediaOrganizer.API   # ← ¡SIEMPRE recompilar tras generar la migración!
```

> - Agrega la columna `UrlNormalizada` con su índice UNIQUE. Esta vez la trampa de la Fase 8 **no** nos agarró: se recompiló inmediatamente después de generar la migración, en el mismo comando.

---

## Fase 10 — Feature v1.3 (fecha de publicación)

**Contexto:** el PRD "Fecha de publicación". Cero herramientas nuevas (reutiliza yt-dlp). Los comandos interesantes fueron de prueba, y uno de ellos me obligó a ser cuidadoso con **tus datos reales**.

### 10.1 Probar yt-dlp en modo metadatos (sin descargar)

```powershell
cd D:\Organizador\tools
.\yt-dlp.exe --dump-single-json --skip-download --no-warnings "https://www.youtube.com/watch?v=jNQXAC9IVRw"
```

> - `--dump-single-json` → imprime TODO el metadato del video como un JSON, sin descargar nada.
> - `--skip-download` → refuerza que no baje el archivo.
> - Sirve para ver qué campos hay (`upload_date`, `timestamp`, `title`, `uploader`…). Así confirmé de dónde sacar la fecha antes de escribir el parser en C#.

### 10.2 La migración de la fase

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add FechaPublicacionLinks --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
dotnet build MediaOrganizer.API
```

> - Agrega `FechaPublicacion` y `FechaPublicacionConsultada`. Rutina ya conocida (recompilar en el mismo paso).

### 10.3 La lección que se repite: NO tocar los ~2000 links reales al probar

El lote de fechas recorre **todos** los links no consultados — en tu inbox son ~2000. Probarlo "de verdad" habría hecho 2000 consultas de red a las plataformas (con riesgo de bloqueo) y mutado tus datos. Lo que hice:

```bash
# Arrancar el lote y cancelarlo A LOS POCOS SEGUNDOS, solo para verificar la máquina de estados
curl -s -X POST http://localhost:5058/api/fechas/actualizar -H "Authorization: Bearer $TOKEN"
sleep 1; curl -s .../api/fechas/actual   # ver "procesando", total 2027
curl -s -X POST http://localhost:5058/api/fechas/cancelar -H "Authorization: Bearer $TOKEN"

# Luego revisar con node:sqlite CUÁNTOS links reales alcanzó a tocar, y REVERTIRLOS
node -e "const {DatabaseSync}=require('node:sqlite'); const db=new DatabaseSync('...organizador.db');
  db.exec('UPDATE Items SET FechaPublicacion=NULL, FechaPublicacionConsultada=0 WHERE Id=67'); db.close();"
```

> - El lote alcanzó a procesar **1** link real (le sacó su fecha correcta) antes de cancelar; lo **revertí** para dejar tus datos intactos.
> - **Doble lección, otra vez:** (1) toda prueba sobre datos reales se limpia después; (2) las acciones "en lote" sobre datos del usuario se prueban con arrancar-y-cancelar, nunca dejándolas correr enteras.

### 10.4 Bug que solo apareció al probar (no al compilar)

Cancelar el lote no interrumpía la consulta del link en curso (esperaba hasta 30 s) y dejaba un `yt-dlp.exe` huérfano. Compilaba perfecto; el problema solo se vio **ejecutando**. Se corrigió enlazando los tokens de cancelación y matando el proceso. Moraleja: `dotnet build` dice que el código es válido, no que haga lo correcto — hay que correrlo.

---

## Fase 11 — Feature v1.4 (inbox recursivo, papelera propia)

**Contexto:** el PRD "Inbox recursivo y papelera propia". Sin herramientas ni paquetes nuevos; los comandos de esta fase fueron la migración de rutina y pruebas de sistema de archivos.

### 11.1 La migración de la fase

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add RutaParaEliminar --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
dotnet build MediaOrganizer.API
```

> - Agrega la columna `RutaParaEliminar` (nullable) a la configuración. Misma rutina: recompilar en el mismo paso.

### 11.2 Probar el escaneo recursivo con una estructura anidada

```bash
mkdir -p "/d/Medios/Inbox/claude-prueba/nivel2"
printf 'video de prueba' > "/d/Medios/Inbox/claude-prueba/nivel2/video-anidado-claude.mp4"
```

> - `mkdir -p` → crea toda la cadena de carpetas de una vez (en bash; el equivalente PowerShell es `New-Item -ItemType Directory -Force`).
> - `printf '...' > archivo` → crea un archivo con ese contenido (un "video" falso basta para probar el movimiento).
> - **El método de prueba:** archivo con nombre inconfundible (`-claude`), dos niveles de profundidad, y verificar después: (1) que el escaneo lo encuentra, (2) que al clasificar termina en `Organizado\Categoría\`, (3) que `claude-prueba\nivel2` desaparecieron por quedar vacías, (4) que la raíz del inbox sigue viva, y (5) que una carpeta CON otro archivo dentro **no** se borra (la salvaguarda importante). Todo con categoría de prueba propia, y limpieza total al final — la rutina de siempre con datos reales cerca.

---

## Fase 12 — Feature v1.5 (espacios de trabajo)

**Contexto:** el PRD "Espacios de trabajo". Fase notable por lo que NO tuvo: **ni migración de EF ni paquetes nuevos** — el registro de espacios es un `espacios.json` de la app y el cambio de BD es DI dinámica. Los comandos fueron de prueba.

### 12.1 Ver el registro de espacios

```powershell
Get-Content D:\Organizador\backend\MediaOrganizer.API\espacios.json
```

> - El archivo que decide qué biblioteca está activa. Se crea solo en el primer arranque (sembrado con "Personal" → tu BD actual). Editarlo a mano no hace falta: la app lo administra por la UI/API.

### 12.2 El error que confirmó un bug real

```
rm: cannot remove 'espacios/pruebaespacio.db': Device or resource busy
```

> - Al intentar borrar la BD de un espacio de prueba (con la app corriendo), Windows la tenía bloqueada: el **pool de conexiones de SQLite** mantiene abiertos los `.db` de espacios anteriores aunque ya no estén activos.
> - **Fix:** llamar `SqliteConnection.ClearAllPools()` al cambiar de espacio. Otra vez la moraleja de siempre: esto no lo detecta ninguna compilación — apareció **ejecutando** la limpieza de datos de prueba.

---

## Fase 13 — Feature v1.8 (categorías-icono y clasificación rápida)

**Contexto:** el PRD "Categorías como iconos + clasificación rápida". Una migración chica (`IconoCategoria`) y, sobre todo, una **lección de pruebas** que se repite.

### 13.1 La migración

```powershell
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add IconoCategoria --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
dotnet build MediaOrganizer.API
```

> - Agrega la columna `Icono`. Rutina ya conocida (recompilar en el mismo paso).

### 13.2 Trampa de la terminal: emojis en el cuerpo del curl

Al probar, un emoji en el body inline salió corrupto:

```bash
# MAL: la consola de Windows convierte 🍳 en "??" antes de que salga el request
curl -d '{"nombre":"X","icono":"🍳"}' ...
# el emoji llegó como U+3F U+3F ("??")
```

> - **No era la app** — la app guardaba U+3F porque el emoji ya venía roto desde la terminal (el codepage de la consola no representa 🍳). Es exactamente la misma trampa que con los acentos (Fase 8).
> - **La forma correcta de probar:** escribir el body con Node (UTF-8 garantizado) y mandarlo como archivo:
> ```bash
> node -e "require('fs').writeFileSync('body.json', JSON.stringify({nombre:'X', icono:'🍳'}))"
> curl --data @body.json ...
> # verificado a nivel de bytes: U+1F373 ✓
> ```
> - **Lección (otra vez):** cuando algo se ve "roto" en una prueba por terminal, sospecha primero del **codepage de la consola**, no de la app. El navegador manda UTF-8 real, así que en el uso normal nunca falla.

### 13.3 Artefacto de prueba: lista de categorías "vieja" en la UI

> - Al crear una categoría por API **con la página ya abierta**, sus botones no aparecían: `useCategories` carga la lista al montar, así que la UI tenía una copia previa. La categoría nueva salió recién tras **recargar** la página. No es un bug — es que el estado del frontend es una foto del momento de carga. Lección para probar UIs con estado: si cambiaste datos por fuera, recarga antes de asumir que algo falla.

---

## Fase 14 — v1.10 renombrado ES → EN

> Cambio transversal sin features nuevas: código, esquema de BD y contrato HTTP a inglés. Lo delicado no fue renombrar, sino **no perder los 15.151 items reales** por el camino.

### 14.1 Inspeccionar la BD real ANTES de escribir la migración

No hay `sqlite3` ni Python en esta máquina, así que se compiló un ejecutor de SQL desechable (proyecto de consola con `Microsoft.Data.Sqlite`) fuera del repo.

```powershell
# Qué valores de enum hay REALMENTE en cada base
SELECT 'TIPO' k, Tipo v, COUNT(*) n FROM Items GROUP BY Tipo
UNION ALL SELECT 'ESTADO', Estado, COUNT(*) FROM Items GROUP BY Estado;
```

> - **Esto encontró el bug más caro de la fase.** El plan listaba 4 UPDATEs de enum. La consulta reveló **89 filas con `Tipo='Archivo'`**, que no estaba en la lista: sin su UPDATE, esos 89 items lanzarían excepción al materializarse. Y la tabla no se llamaba `MediaItems` (como decía el SQL de ejemplo del plan) sino **`Items`**: EF toma el nombre del `DbSet`, no el del tipo.
> - **Lección:** consulta los datos reales antes de confiar en un documento, aunque lo hayas escrito tú.

### 14.2 Generar la migración… y tirar su contenido

```powershell
dotnet ef migrations add RenombradoEsquemaIngles --project backend/MediaOrganizer.Infrastructure --startup-project backend/MediaOrganizer.API
# → "An operation was scaffolded that may result in the loss of data."
```

> - EF compara el modelo nuevo contra el snapshot viejo y **no puede saber** que `Categorias` y `Categories` son la misma tabla renombrada: generó `DropTable` + `CreateTable` de 7 tablas. Aplicarlo habría **borrado los datos**. Incluso emparejó mal columnas por posición (`RutaActual` → `PublishedAt`).
> - Se conservó lo autogenerado que **sí** sirve (el `.Designer.cs` y el snapshot del modelo) y se **reescribió a mano** el cuerpo con `RenameTable`/`RenameColumn`, que preservan los datos.

### 14.3 Probar la migración sobre COPIAS antes de tocar lo real

```powershell
dotnet ef migrations script 20260711205746_IconoCategoria 20260716181758_RenombradoEsquemaIngles `
  --project backend/MediaOrganizer.Infrastructure --startup-project backend/MediaOrganizer.API -o rename.sql
# aplicar rename.sql sobre copias de organizador.db y videos.db, y verificar
```

> - `PRAGMA integrity_check` → `ok`, `PRAGMA foreign_key_check` → vacío, y los conteos intactos. Solo entonces se aplicó a las bases reales.

### 14.4 El `;` que EF no pone

El script generado fallaba con ``near "UPDATE": syntax error``.

> - **Causa:** EF añade el terminador `;` a las operaciones que genera él (`ALTER TABLE`…), pero inserta el texto de `migrationBuilder.Sql("…")` **verbatim**. Sin `;`, varias sentencias seguidas son un error de sintaxis.
> - **Por qué no se ve con `database update`:** ahí cada comando se envía suelto. Solo aparece al generar el *script*, que es lo que se usaría para desplegar.
> - **Regla:** todo `migrationBuilder.Sql(...)` termina en `;`.

### 14.5 Migrar los dos espacios por la vía de la app

```powershell
# Arrancar la API migra la BD del espacio ACTIVO. Para el otro, activarlo:
curl -X POST http://localhost:5058/api/workspaces/activate -H "Content-Type: application/json" -d '{"name":"videos"}'
curl -X POST http://localhost:5058/api/workspaces/activate -H "Content-Type: application/json" -d '{"name":"Personal"}'
```

> - `api/workspaces` es anónimo a propósito (el login lo necesita antes de que exista token), así que esto funciona sin credenciales.

### 14.6 Verificar el contrato y el claim del token

```powershell
# El token de un espacio debe ser RECHAZADO en otro (RF-E07)
curl -H "Authorization: Bearer $TOKEN_DE_PERSONAL" http://localhost:5058/api/inbox   # → 401 con "videos" activo
```

> - Confirma el renombrado del claim `espacio` → `workspace` de punta a punta.

### 14.7 El bug que ningún compilador vio

Renombrar variables con `sed` sobre palabras como `\bestado\b` o `\bnombre\b` **reescribió también comentarios y textos de la interfaz**:

```
"Cola de pending"                    ← se veía en pantalla
"📅 Actualizar dates"                ← se veía en pantalla
"Convertir en video y classify"      ← botón
"El name del espacio es obligatorio" ← mensaje de error
```

> - **Todo compilaba y `tsc` pasaba limpio.** Los strings no los revisa nadie.
> - Aparecieron **usando la app** y con un barrido explícito de cadenas que buscara palabras inglesas dentro de texto español.
> - **Otro clásico:** un `\b` en el *reemplazo* de `sed` (no en el patrón) no es un límite de palabra, es basura literal: `carpetaPapelera` → `toDeleteFolderb`.
> - **Lección:** un reemplazo global no distingue código de idioma. Tras cada `sed`, revisar el diff de comentarios y cadenas — o no usar `sed` donde el idioma importa.

### 14.8 Un archivo entero se escapó del inventario

El barrido inicial buscaba una **lista de palabras** (`categoria`, `nombre`, `ruta`…). `Pbkdf2PasswordHasher.cs` estaba 100% en español (`Iteraciones`, `TamanoSal`, `sal`, `partes`, `hashEsperado`) y **no apareció**: ninguna de sus palabras estaba en la lista.

> - Se encontró al final, con un barrido que extraía **todos** los identificadores y filtraba después.
> - **Lección:** un inventario por lista de palabras solo encuentra lo que ya sospechas. Para "¿queda algo?", extrae todo y filtra, no busques lo que esperas.
> - El formato del hash (`{iteraciones}.{sal}.{hash}`) guarda el **valor** `100000`, no el nombre de la constante: las contraseñas existentes siguen validando. Verificado comparando el formato de los hashes viejos con uno nuevo.

---

## Fase 15 — v1.11 previsualización de links y layout del visor

Fase **sin migración**: los metadatos de preview no se persisten. Se verificó
que el arranque dijera `No migrations were applied. The database is already up
to date.`

### 15.1 Probar el endpoint nuevo y medir el caché

```powershell
$token = (Invoke-RestMethod -Uri "http://localhost:5058/api/auth/login" -Method Post `
  -ContentType "application/json" `
  -Body (@{ email="v111.preview@test.local"; password="contrasena-de-ejemplo" } | ConvertTo-Json)).token
$H = @{ Authorization = "Bearer $token" }
$sw = [System.Diagnostics.Stopwatch]::StartNew()
Invoke-RestMethod -Uri "http://localhost:5058/api/links/2112/preview" -Headers $H
$sw.Elapsed.TotalSeconds
```

> - El `Stopwatch` es la verificación del caché (RF-C6): la **primera** llamada
>   tardó 4–5 s; la segunda, **2–124 ms**. Sin medir, "está cacheado" es una
>   creencia.
> - Los tres links de prueba cubrían los tres caminos: YouTube público (yt-dlp
>   ✅ con duración y canal), un id inventado (⛔ `PrivateOrDeleted`) y un
>   artículo de MDN (respaldo Open Graph).

### 15.2 Datos de prueba: generar el video y la imagen con ffmpeg

El inbox real son **2.002 links y ningún archivo**, así que los criterios de
"Eliminar encima del visor en los tres tipos" y el modo rápido no se podían
verificar sin material. Se generó con el ffmpeg que ya vive en `tools/`:

```powershell
$ff = "D:\Organizador\tools\ffmpeg.exe"
& $ff -y -f lavfi -i "color=c=teal:s=640x360:d=1" -frames:v 1 "D:\Medios\Inbox\[TEST] imagen v111.png"
& $ff -y -f lavfi -i "testsrc=size=640x360:rate=15:duration=5" -f lavfi -i "sine=frequency=440:duration=5" `
     -c:v libx264 -pix_fmt yuv420p -c:a aac -shortest "D:\Medios\Inbox\[TEST] video v111.mp4"
```

> - `-f lavfi` genera video/audio **sintético**: no hace falta buscar un archivo
>   real ni copiar nada del usuario.
> - **Trampa de PowerShell:** `Get-ChildItem -Filter "[TEST]*"` **no encuentra
>   nada**. Los corchetes son comodines: `[TEST]` significa "un carácter que sea
>   T, E o S". Hay que usar `-LiteralPath`, o escapar con backtick
>   (`` "`[TEST`]*" ``). Parecía que ffmpeg había fallado y los archivos estaban
>   perfectamente creados.
> - Escribir en `D:\Medios\` es tocar el disco del usuario: **se pidió
>   autorización antes**, y se borraron al terminar.

### 15.3 Bug 12 — cuando el código HTTP miente (200 = muro de login)

Con los links **reales** del usuario, el primer item del inbox mostraba:

```
✅ DISPONIBLE
Inicia sesión o regístrate para verlo
```

El badge contradiciéndose a sí mismo, en el caso **más frecuente** de este
inbox (la mayoría son Facebook e Instagram).

> - **Causa:** Facebook responde **HTTP 200** sirviendo su pantalla de login. El
>   mapeo iba por código HTTP, y 200 significa "te devolví una página", no "te
>   devolví la página que pediste".
> - **Arreglo:** `LinkPreviewMapper.LooksLikeLoginWall(title)` — se mira el
>   **título**, y se exige que sea corto (≤120 caracteres) para no marcar un
>   artículo legítimo que hable de inicios de sesión.
> - **Es una heurística y está admitido como tal** en el snapshot: si Facebook
>   cambia ese texto, los links volverán a verse ✅ hasta que se agregue la frase.
> - **Lección:** un código 2xx no garantiza que el contenido sea el pedido. Ante
>   plataformas que no usan 401/403, hay que mirar *qué* devolvieron.
> - **Solo apareció ejecutando con datos reales.** Los tres links de prueba
>   (YouTube, MDN) funcionaban perfectamente: ninguno era Facebook.

### 15.4 Bug 13 — dos hermanos de React con la misma `key`

La consola del navegador escupía, al navegar el inbox:

```
Encountered two children with the same key, `%s`.  2112
```

> - **Causa:** `MediaPreview` ya usaba `key={current.id}`, y el nuevo
>   `LinkPreviewPanel` se agregó **en el mismo `Stack`** con esa misma key. Las
>   keys deben ser únicas **entre hermanos**, y estos dos lo eran.
> - **Arreglo:** `key={`preview-${current.id}`}` — prefijada.
> - **Trampa al verificar:** tras arreglarlo, la consola **seguía mostrando los
>   mismos errores**: eran el búfer acumulado de antes del arreglo. Se confirmó
>   instrumentando `console.error` para contar solo los **nuevos**:

```js
window.__dup = []; const orig = console.error;
console.error = function (...a) {
  if (String(a[0]).includes('same key')) window.__dup.push(a.slice(1).join(' '));
  return orig.apply(this, a);
};
// …navegar por varios items…
window.__dup.length   // 0 = arreglado de verdad
```

> - **Lección:** "la consola muestra el error" y "el error se sigue
>   produciendo" no son lo mismo. Con un búfer acumulado, hay que distinguir lo
>   viejo de lo nuevo antes de dar algo por arreglado — o por roto.

### 15.5 Limpieza: identificar por valor exacto, nunca por id adivinado

```powershell
$inbox = Invoke-RestMethod -Uri "http://localhost:5058/api/inbox" -Headers $H
$test = $inbox | Where-Object {
  $_.name -like "``[TEST``]*" -or $_.url -eq "https://www.youtube.com/watch?v=dQw4w9WgXcQ" }
foreach ($t in $test) { Invoke-RestMethod -Uri "http://localhost:5058/api/items/$($t.id)" -Method Delete -Headers $H }
```

> - Se filtra por **URL exacta** y por el prefijo `[TEST]`, y recién de ahí sale
>   el id. Nunca al revés.
> - **La verificación de que la limpieza funcionó** es el conteo: el inbox
>   volvió a **1.999**, exactamente el número previo a las pruebas.

---

## Fase 16 — Preparación para publicar (portafolio)

Diciembre de 2026. Sin features nuevas: dejar el repositorio listo para hacerlo
público sin filtrar nada. Ver [ESTADO-DEL-SISTEMA §7](ESTADO-DEL-SISTEMA.md).

### 16.1 Revisar TODO el historial, no solo los archivos actuales

```bash
git log -p --all | grep -inE '^\+.*("key"|secret|password\s*[:=])'   # secretos
git log -p --all | grep -oiE '[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}' | sort | uniq -c   # correos
git log --all --format='%ae' | sort | uniq -c                         # autores de commits
git log --all --name-only --format= | grep -iE '\.db|espacios\.json'  # ¿se commiteó algún dato?
```

> - Un archivo borrado hoy **sigue en el historial**: por eso se busca en
>   `git log -p --all` y no en la carpeta.
> - Resultado: la clave JWT de `appsettings.json` (desde el primer commit), el
>   correo personal en 13 de 14 commits y dos contraseñas de ejemplo en este
>   documento. Ninguna base de datos entró nunca al repo.

### 16.2 Clave JWT a *user secrets*

```powershell
cd backend\MediaOrganizer.API
dotnet user-secrets init                       # agrega UserSecretsId al .csproj
dotnet user-secrets set "Jwt:Key" "<clave aleatoria de 32+ caracteres>"
dotnet user-secrets list
```

> - *User secrets* guarda la clave en el perfil de Windows, fuera del repo, y en
>   modo Development pisa a la de `appsettings.json`, que queda como placeholder.

### 16.3 Dependencias con vulnerabilidades conocidas

```powershell
cd frontend ; npm audit ; npm audit fix          # sin --force: no sube de versión mayor
cd backend  ; dotnet list MediaOrganizer.slnx package --vulnerable --include-transitive
```

> - La de SQLite llegaba **transitiva** (EF Core 8.0.11 → SQLitePCLRaw 2.1.6). Se
>   corrigió con un `PackageReference` explícito a `SQLitePCLRaw.bundle_e_sqlite3`
>   2.1.14, que gana sobre la versión transitiva sin cambiar EF Core.

### 16.4 Proyecto de tests

```powershell
cd backend
dotnet new xunit -n MediaOrganizer.Tests -o MediaOrganizer.Tests
dotnet sln MediaOrganizer.slnx add MediaOrganizer.Tests\MediaOrganizer.Tests.csproj
dotnet test MediaOrganizer.slnx
```

> - **Bug:** `dotnet new xunit --framework net8.0` falla con el SDK 10 (la
>   plantilla ya no ofrece net8.0). Se creó con el default y se cambió a mano a
>   `net8.0` + `RollForward=LatestMajor`, igual que la API.

### 16.5 Verificar sin tocar los datos reales

```bash
dotnet run --no-build -- "--Workspaces:RegistryPath=$D/espacios.json" "--Workspaces:DbFolder=$D/espacios" \
  "--ConnectionStrings:Default=Data Source=$D/demo.db" "--Downloads:TempPath=$D/tmp"
```

> - **Hallazgo:** el `espacios.json` de esta carpeta apunta el espacio "videos" a
>   `D:\Organizador\...\videos.db`, **otra copia** del proyecto con datos más
>   nuevos. Levantar el backend tal cual habría corrido migraciones sobre esa base.
>   Las opciones de configuración se pueden pisar por línea de comandos, así que
>   el backend arrancó con un registro, una base y un temporal propios, en una
>   carpeta descartable.
> - Con eso se probaron por HTTP el login con la clave nueva, la categoría `..`
>   (400), la previsualización y la descarga con los argumentos nuevos de yt-dlp.
> - **Bug conocido, otra vez:** crear la categoría "Música" con `curl` desde Git
>   Bash dio 400: la terminal de Windows rompe los acentos y emojis antes de
>   enviarlos. Se sembraron los datos con un script de Node (UTF-8 sin problemas).

### 16.6 Capturas para el README

```powershell
chrome.exe --headless=new --user-data-dir=<perfil temporal> --hide-scrollbars `
  --window-size=1440,900 --virtual-time-budget=20000 `
  --screenshot=inbox.png http://localhost:5173/
```

> - **Bug:** controlar Chrome por el protocolo de DevTools daba capturas en blanco
>   o de la pantalla de login, según el momento. `--screenshot` con
>   `--virtual-time-budget` espera a que la página termine de cargar y salió
>   estable a la primera.
> - La sesión ya estaba en el `localStorage` del perfil temporal; el Chrome del
>   usuario no se tocó.

### 16.7 Copia de exportación con el historial limpio

```powershell
.\scripts\exportar-portafolio.ps1        # genera ..\Organizador-portafolio
gitleaks git ..\Organizador-portafolio   # el script ya lo corre al final
```

> - El repo de trabajo **no se sube**: una rama arrastra el historial completo,
>   con los secretos que tenga. El script clona, reescribe con `git-filter-repo`
>   (clave JWT → placeholder, autor → correo noreply) y verifica.
> - La reescritura es **determinista**: mismos commits, mismos hashes. Al
>   regenerar la copia, el push solo agrega los commits nuevos, sin `--force`.

---

## Comandos de utilidad y limpieza

Estos aparecieron entre fases para reiniciar procesos o limpiar datos de prueba.

```powershell
Get-Process -Name "MediaOrganizer.API" -ErrorAction SilentlyContinue | Stop-Process -Force
```

> - `Get-Process -Name "..."` → busca el **proceso** en ejecución con ese nombre (la API corriendo).
> - `| Stop-Process -Force` → lo **detiene** a la fuerza. Se usó para liberar el puerto 5058 y el archivo `.db` antes de recompilar o reiniciar.
> - `-ErrorAction SilentlyContinue` → si el proceso no estaba corriendo, no protesta.

```powershell
Remove-Item "D:\Organizador\backend\MediaOrganizer.API\organizador.db*" -Force -ErrorAction SilentlyContinue
```

> - Borra la **base de datos de prueba** (y sus archivos auxiliares `-wal`/`-shm`, por eso el `*` al final).
> - **Por qué:** "resetear" la app a cero. Los archivos ya organizados en disco **no** se tocan; solo se descarta el registro de metadatos. Al volver a arrancar, la migración recrea la BD vacía.

```powershell
New-Item -ItemType File -Path iniciar.bat   # (ejemplo del tipo de utilidades)
```

*(Nota: los comandos `curl` de prueba y algunos `rm`/`ls` de limpieza se ejecutaron en el intérprete Bash, no en PowerShell; se incluyeron arriba donde eran relevantes.)*

---

## Tabla resumen de comandos

| Comando | Para qué sirve |
|---|---|
| `dotnet --version` · `--list-sdks` · `--list-runtimes` | Ver versiones de .NET instaladas |
| `node --version` · `npm --version` | Ver versiones de Node/npm |
| `dotnet new sln -n <nombre>` | Crear una solución (contenedor de proyectos) |
| `dotnet new classlib -n <nombre>` | Crear una biblioteca de clases (una capa) |
| `dotnet new webapi --use-controllers` | Crear el proyecto de API web |
| `dotnet sln add <proyectos>` | Enlazar proyectos a la solución |
| `dotnet restore` | Descargar los paquetes NuGet declarados |
| `dotnet build` | Compilar la solución |
| `dotnet run --no-build` | Ejecutar la API (sin recompilar) |
| `dotnet new tool-manifest` | Registrar herramientas locales del proyecto |
| `dotnet tool install dotnet-ef --version 8.0.11` | Instalar EF Core Tools |
| `dotnet ef migrations add <nombre>` | Generar una migración (plano del esquema) |
| `dotnet ef migrations script <desde> <hasta> -o archivo.sql` | Generar el SQL de la migración (para revisarlo o desplegar) |
| `dotnet ef database update` | Aplicar migraciones a la BD |
| `npm create vite@latest <carpeta> -- --template react-ts` | Generar proyecto React+TS |
| `npm install` | Instalar dependencias del `package.json` |
| `npm install <paquete>` | Agregar una dependencia (runtime) |
| `npm install -D <paquete>` | Agregar una dependencia de desarrollo |
| `npm run dev` | Servidor de desarrollo del frontend |
| `npm run build` | Compilar el frontend para producción |
| `Get-ChildItem` | Listar archivos (ls/dir) |
| `New-Item -ItemType Directory -Force` | Crear carpeta (mkdir -p) |
| `Remove-Item -Force -ErrorAction SilentlyContinue` | Borrar archivos sin fallar si no existen |
| `Get-Process \| Stop-Process -Force` | Detener un proceso en ejecución |

### Piezas de sintaxis de PowerShell que se repiten

| Símbolo / opción | Significado |
|---|---|
| `;` | Encadena comandos en una línea (siempre ejecuta el siguiente) |
| `\|` | Pipe: pasa la salida de un comando como entrada del siguiente |
| `$env:NOMBRE = 'valor'` | Leer/definir una variable de entorno |
| `2>&1` | Unir el flujo de errores con el de salida (para filtrarlos juntos) |
| `\| Select-Object -Last N` | Quedarse con las últimas N líneas (como `tail`) |
| `\| Out-Null` | Descartar la salida (silenciar) |
| `-Force` | Forzar la acción sin preguntar / sin fallar si ya existe |
| `-ErrorAction SilentlyContinue` | Ignorar errores y continuar |
| `$_` | "El elemento actual" dentro de un `ForEach-Object` |

---

## Comandos del día a día

Para **usar** la app ya construida solo necesitas estos, en dos terminales:

```powershell
# Terminal 1 — Backend
cd D:\Organizador\backend\MediaOrganizer.API
dotnet run

# Terminal 2 — Frontend
cd D:\Organizador\frontend
npm run dev
```

Y ocasionalmente:

```powershell
# Resetear la base de datos (los archivos organizados NO se borran)
Remove-Item D:\Organizador\backend\MediaOrganizer.API\organizador.db* -Force

# Tras clonar el proyecto en otra PC: restaurar herramientas y dependencias
cd D:\Organizador\backend ; dotnet tool restore ; dotnet restore
cd D:\Organizador\frontend ; npm install

# Crear una migración nueva tras cambiar una entidad
cd D:\Organizador\backend
$env:DOTNET_ROLL_FORWARD='LatestMajor'
dotnet ef migrations add NombreDelCambio --project MediaOrganizer.Infrastructure --startup-project MediaOrganizer.API
```

> - `cd` → *change directory*, cambia la carpeta actual de la terminal.
> - `dotnet tool restore` → reinstala las herramientas locales listadas en `dotnet-tools.json` (por eso ese archivo se versiona en el repo).
