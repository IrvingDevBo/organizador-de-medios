# CLAUDE.md — instrucciones para agentes en este repositorio

Organizador Personal de Medios: app **local** (.NET 8 + React) para clasificar
videos, imágenes y links. **Está en uso real con datos del usuario.**

Antes de nada, lee [ESTADO-DEL-SISTEMA.md](ESTADO-DEL-SISTEMA.md) (qué existe hoy)
y [METODOLOGIA-PROYECTOS.md](METODOLOGIA-PROYECTOS.md) (cómo se trabaja).
[INVENTARIO-DOCUMENTOS.md](INVENTARIO-DOCUMENTOS.md) dice qué documento sirve para qué.

---

## ⚠️ Los datos son reales

Hay **15.151 items** del usuario en dos bases: `organizador.db` (Personal, 2.028)
y `espacios/videos.db` (videos, 13.123). Las `.db` y `espacios.json` están en
`.gitignore`: **los datos nunca entran al repositorio**.

- **Respalda antes de cualquier migración** (copiar los `.db` basta).
- **Nunca** ejecutes una migración destructiva sin probarla en una **copia**.
- Los archivos del disco (`D:\Medios\`, `D:\Videos\`) son del usuario: la app
  nunca borra permanentemente ni sobrescribe.
- Datos de prueba: emails `*@test.local`, prefijo `[TEST]`. **Límpialos siempre al
  terminar, identificando por valor exacto, nunca por id adivinado.** Los datos no
  están separados por usuario: una cuenta de prueba ve la biblioteca real.

## Idioma: la convención más importante

| Qué | Idioma |
|---|---|
| Código: tipos, miembros, variables, archivos, rutas HTTP, esquema de BD | **inglés** |
| Comentarios educativos | **español** |
| Textos de la interfaz | **español** |
| Documentación | **bilingüe** (`.md` / `.en.md`) |

**No traduzcas los nombres propios:** `Organizador`/`MediaOrganizer`,
`organizador.db`, `espacios.json`, la carpeta `_Para eliminar`, el marcador
`.organizador-espacio` y las claves `organizador_token`/`organizador_email`.
Tampoco `hashtag`/`etiqueta` en `DICTATION_REGEX`: son palabras que el usuario
**pronuncia**.

> 🚨 **Nunca renombres con `sed` sobre palabras sueltas** (`\bestado\b`,
> `\bnombre\b`). Reescribe comentarios y **textos de la interfaz**, y **todo sigue
> compilando**. Ya pasó en v1.10: quedaron "Cola de pending" y "Actualizar dates"
> en pantalla. Si usas `sed`, revisa el diff de comentarios y cadenas después.
> Detalle: un `\b` en el *reemplazo* de sed no es un límite de palabra, es basura
> literal. Ver [CONCEPTOS §41](CONCEPTOS.md#41-renombrar-un-sistema-vivo-migraciones-de-datos-y-el-idioma-como-capa).

## Comandos

```powershell
# Backend (puerto 5058)
cd backend\MediaOrganizer.API ; dotnet run

# Frontend (puerto 5173 — FIJO: el CORS del backend lo exige)
cd frontend ; npm run dev

dotnet build backend/MediaOrganizer.slnx      # compilar
dotnet test backend/MediaOrganizer.slnx       # tests (xUnit, política pura)
cd frontend ; npx tsc -b ; npm run lint       # typecheck + lint
```

- **Detén el backend antes de compilar**: si está corriendo, bloquea los archivos.
- Los tests cubren **solo la política pura** (`backend/MediaOrganizer.Tests`). Lo
  demás **se verifica ejecutando**: API por HTTP + la app en el navegador. Todos
  los bugs registrados aparecieron ejecutando, ninguno compilando.
- Para verificar **sin tocar los datos reales**, levanta el backend con un registro
  de espacios aislado: `dotnet run -- --Workspaces:RegistryPath=<tmp>/espacios.json
  --Workspaces:DbFolder=<tmp>/espacios "--ConnectionStrings:Default=Data
  Source=<tmp>/demo.db" --Downloads:TempPath=<tmp>/tmp`. Ojo: el `espacios.json`
  real apunta a bases con rutas absolutas (incluso en `D:\Organizador`).

## Repositorio público (portafolio)

- **Este repo de trabajo NUNCA se sube.** Lo público es una copia de exportación
  con el historial limpio: `scripts/exportar-portafolio.ps1` la genera en
  `..\Organizador-portafolio` y el push se hace desde ahí. Un hook `pre-push`
  bloquea el push desde aquí.
- La clave JWT real vive en *user secrets*; la de `appsettings.json` es un
  placeholder público. No pongas secretos en archivos versionados.
- Todo lo que se commitea **se publica**: nada de datos personales, rutas
  privadas ni correos reales en código, docs o mensajes de commit.

## Trampas ya pagadas (no las repitas)

| Trampa | Qué hacer |
|---|---|
| Los enums se guardan como **texto** (`HasConversion<string>`) | Renombrar un miembro del enum **es una migración de datos**, no solo de código |
| El scaffolding de EF ante un renombrado | Genera `DropTable`+`CreateTable` (**borra los datos**). Escribe `RenameTable`/`RenameColumn` a mano |
| `migrationBuilder.Sql("…")` | EF lo inserta **verbatim**: termina la sentencia en `;` o el script generado es inválido |
| La tabla de `MediaItem` | Se llama **`Items`**, no `MediaItems`: EF usa el nombre del `DbSet` |
| `espacios.json` y `appsettings.json` | Ligan **por nombre de propiedad**. Si renombras un Options, migra el archivo o el binding cae al default **en silencio** |
| Screenshots del navegador con timers | Dan timeout. Verifica por DOM/texto (`get_page_text`, `read_page`) |
| Emojis por la terminal de Windows | El codepage los convierte en `??` antes de salir. Prueba los emojis por el navegador |
| Inventariar con lista de palabras | Solo encuentra lo que ya sospechas (así se escapó `Pbkdf2PasswordHasher.cs` entero). Extrae **todo** y filtra después |
| Lanzar un proceso con `Arguments = $"... \"{url}\""` | Una comilla en el dato inyecta opciones (`--exec` en yt-dlp). Usa `ArgumentList` (o el constructor con `IEnumerable<string>`) y `--` antes del dato |
| Nombres que escribe el usuario y se vuelven carpetas | `GetInvalidFileNameChars` no rechaza `.` ni `..`. Valida también eso y el punto o espacio final (`CategoryFolderName.IsSafe`) |
| `.slnx` en el CI | Exige SDK 9.0.200+. El CI instala el SDK 10 aunque los proyectos sean `net8.0` |

Más, con su explicación: [COMANDOS.md](COMANDOS.md) (bugs por fase) y
[METODOLOGIA-PROYECTOS §6](METODOLOGIA-PROYECTOS.md).

## Arquitectura en dos líneas

Backend: Clean Architecture, `Domain` → `Application` → `Infrastructure` → `API`;
las dependencias apuntan **siempre hacia adentro** (si ves un `using` de EF Core en
Domain/Application, algo está mal). Frontend: *feature folders*
(Page → hook → service → apiClient).

**La política pura va separada de la mecánica de I/O**: `UrlNormalizer`,
`TextNormalizer`, `HashtagExtractor` y `SupportedFormats` no tocan disco ni BD.

Diagramas: [ARQUITECTURA.md](ARQUITECTURA.md).

## Antes de dar algo por terminado

1. **Verifica ejecutando**, no solo compilando (API + navegador, consola limpia).
2. **Actualiza el snapshot PRIMERO**, luego los aditivos ([INVENTARIO](INVENTARIO-DOCUMENTOS.md)).
3. Cada `.md` que toques, toca su `.en.md` en el mismo commit.
4. Limpia los datos de prueba.
5. **Pide autorización** antes de: librerías nuevas, cambios de alcance, features
   extra, o tocar la máquina del usuario. Al pedir, **da una recomendación
   concreta con su justificación**, no un menú.
