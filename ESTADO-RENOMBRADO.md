# 🚧 Estado del renombrado ES → EN (documento temporal)

> **Léeme al retomar.** Documento de trabajo, NO es el snapshot definitivo del
> sistema (`ESTADO-DEL-SISTEMA.md` se creará en el PASO 2 de la metodología).
> **Bórrame** cuando el renombrado esté terminado y documentado.
>
> **Última actualización:** 2026-07-16

---

## ⚠️ La app NO arranca ahora mismo (estado intermedio esperado)

El **código dice `Type`/`Name`** pero la **BD sigue con `Tipo`/`Nombre`**. Es un
punto intermedio de un renombrado autorizado, no un bug. Se arregla con el
bloque 1 de "Lo que falta".

---

## Red de seguridad (verificada)

| Qué | Dónde | Verificado |
|---|---|---|
| Código antes del renombrado | git, commit `f683b90` | working tree limpio, 178 archivos |
| Backend ya renombrado | git, commit `83c6291` | compila, 0 errores |
| BDs del usuario | `_backups/2026-07-16_1124/` | integridad `ok`; 2.028 y 13.123 items |

**Revertir código:** `git reset --hard f683b90`
**Restaurar datos:** copiar los `.db` del backup a `backend/MediaOrganizer.API/`
y `backend/MediaOrganizer.API/espacios/`.

---

## ✅ Hecho

- **Backend 100% en inglés en su superficie pública y compilando** (commit `83c6291`).
  - Entidades: `Category`, `User`, `Settings`, `Tag`, `ItemTag`, `CategoryField`, `ItemFieldValue`, `MediaItem`.
  - Enums: `ItemType` (Video/Image/Link/File), `ItemStatus` (Inbox/Pending/Classified/Missing).
  - Servicios, repositorios, DTOs, puertos, validadores.
  - Rutas: `api/categories`, `api/settings`, `api/library`, `api/tags`, `api/downloads`, `api/dates`, `api/trash`, `api/workspaces` (+ `auth`, `inbox`, `items`, `links`, `media`).
- **Comentarios educativos: en español** (decisión del usuario).
- **Migraciones existentes: NO se tocaron** — son el histórico del esquema.

---

## ❌ Lo que falta (en este orden)

### 1. Que la app vuelva a arrancar — BLOQUE CRÍTICO

- **Migración EF del esquema:** `RenameTable` + `RenameColumn` para todas las tablas/columnas.
- **⚠️ TRAMPA DESCUBIERTA — los enums se guardan como TEXTO** (`HasConversion<string>`).
  Las 15.151 filas tienen `'Imagen'`, `'Pendiente'`, `'Clasificado'`, `'Faltante'`.
  La migración **debe incluir SQL de datos**, no solo esquema:
  ```csharp
  migrationBuilder.Sql("UPDATE MediaItems SET Type='Image' WHERE Type='Imagen'");
  migrationBuilder.Sql("UPDATE MediaItems SET Status='Pending' WHERE Status='Pendiente'");
  migrationBuilder.Sql("UPDATE MediaItems SET Status='Classified' WHERE Status='Clasificado'");
  migrationBuilder.Sql("UPDATE MediaItems SET Status='Missing' WHERE Status='Faltante'");
  ```
  (`Video`, `Link` e `Inbox` no cambian.)
- **Aplicar a los DOS espacios:** `organizador.db` (Personal) y `espacios/videos.db`.
  La app migra al arrancar y al activar un espacio.
- **`espacios.json`:** el registro se lee con las claves `Activo`/`Espacios`/`Nombre`/`Archivo`.
  Si se renombran las propiedades C# sin migrar el archivo, **se pierde el registro del
  espacio "videos"**. Migrar el archivo (o `[JsonPropertyName]`).
- **`appsettings.json`:** secciones `Descargas` → `Downloads`, `Espacios` → `Workspaces`
  (las clases `DownloadSettings`/`WorkspacesSettings` ya esperan los nombres nuevos).

### 2. Frontend completo
- `types.ts`, servicios, hooks, componentes.
- **El contrato JSON ya cambió:** el backend responde `"image"`/`"file"` (antes `"imagen"`/`"archivo"`)
  y `"pending"`/`"classified"`/`"missing"`; las rutas también.
- Claves de `localStorage` (`organizador_token`, `clasif_rapida`, `clasif_orden`).

### 3. Variables locales
Dentro de los métodos siguen en español (`usuario`, `nombre`, `resultado`, `carpetaTmp`…).
**No se pueden renombrar con un script:** esas palabras aparecen en los comentarios en
español y en textos de UI, y un reemplazo global los corrompe. Requiere pasada manual.

### 4. PASO 2 de la metodología (documentación)
CLAUDE.md + README, CONCEPTOS, ARQUITECTURA, COMANDOS, ESTADO-DEL-SISTEMA,
INVENTARIO-DOCUMENTOS — **bilingüe** (`.md` / `.en.md`) y con los ejemplos de código en inglés.
Hacer **después** de que la app funcione, para que el snapshot refleje la realidad.

---

## Lo que NO se renombra (decisión: son datos/contenido, no código)

- Textos de la UI en español.
- Nombre de la carpeta física `_Para eliminar` (contiene archivos del usuario).
- El archivo marcador `.organizador-espacio` (ya existe en las carpetas del usuario).
- Los PRDs y los comentarios educativos.

---

## Convenciones adoptadas (desde ahora, no retroactivo)

- **Código en inglés**, **comentarios educativos en español**, **documentación bilingüe**.
- Puerto **5173 fijo** para el frontend: el CORS del backend lo exige
  (se descartó el proxy de Vite / ruta relativa que sugiere la metodología).
- El stack existente manda; la metodología se adopta desde ahora.

---

## Datos del entorno (verificados 2026-07-16)

- SDK .NET 10.0.203 (sin runtime 8 → `RollForward=LatestMajor`); Node 24.16.
- `Infrastructure` y `API` son `net8.0-windows` + `UseWindowsForms` (papelera de Windows).
- Espacios: **Personal** → `D:\Medios\` (2.028 items) · **videos** → `D:\Videos\` (13.123 items, 13.055 en inbox).
- Sin tests automatizados.
- ⚠️ **Rendimiento a 13k items: por verificar** — el fix v1.6 se midió con ~2.000.
  `GET /api/inbox` en Personal (1.999 items): 194 ms / 909 KB. Para medir "videos"
  hacen falta las credenciales de ese espacio.
