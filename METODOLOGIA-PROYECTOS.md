# 🧭 Metodología para crear proyectos (destilada de Chunker)

> **Qué es:** el método con el que se construyó Chunker de cero a v0.5, listo para **reutilizarlo en un proyecto de cualquier otro tema**. Evolución de `PLANTILLA-especificaciones-y-forma-de-trabajo.md`, con las **correcciones aprendidas** durante el proyecto.
>
> **Cómo usarlo:** copia este archivo al repo nuevo, rellena la sección 1 con tu tema, y entrégalo junto a tu PRD como instrucciones iniciales.
>
> **Actualizado:** 2026-07-14

---

## ⭐ Cambio importante respecto a la plantilla original

> **CADENCIA — regla corregida (2026-07-14).**
> Cuando un PRD tiene **varias sub-fases o versiones**, se implementan **AGRUPADAS**: todo el código de corrido y **UNA SOLA pasada de verificación** + una sola de documentación **al final**.
>
> ❌ **Ya no:** implementar → verificar → documentar → parar; y repetir por cada sub-fase. (Así se hizo la Fase 5 de Chunker: cinco ciclos completos. Demasiadas paradas, verificación repetitiva, ritmo lento.)
>
> ✅ **Ahora:** agrupar sub-fases → implementar todo → **una** verificación integral → **una** tanda de documentación → **un** checkpoint.
>
> **Se sigue parando SOLO para:**
> - Decisiones que requieren **autorización** (librería nueva, cambio de alcance, cambio en la máquina del usuario).
> - Cuando **algo se rompe** y cambia el plan.
>
> **Lo que NO cambia:** se sigue **verificando ejecutando** (no solo compilando), y se sigue limpiando los datos de prueba. Solo cambia *cuándo*: agrupado al final, no por sub-fase.
>
> **Contrapartida honesta:** agrupar significa que un error de diseño se detecta más tarde y con más código encima. Se compensa (a) verificando de verdad al final, incluida la app en el navegador, y (b) parando igual si algo huele mal a mitad.

---

## 1. Contexto del proyecto — *(rellenar)*

te mandare el prd como un archivo aparte

---

## 2. Stack de referencia (cambiar si tu tema pide otro; conservar los principios)

**Backend — .NET (Clean Architecture, 4 capas):**
- `Domain` (entidades puras, sin dependencias) → `Application` (casos de uso, DTOs, validación) → `Infrastructure` (EF Core, persistencia) → `API` (controllers, composition root).
- **Regla de oro:** las dependencias apuntan **siempre hacia adentro**. Si aparece un `using` de EF Core o ASP.NET en Domain/Application, algo está mal.
- **SQLite + EF Core** Code First, migraciones que se aplican solas al arrancar.
- **JWT** (hash PBKDF2), **FluentValidation**, **middleware global de excepciones**, **Swagger** con botón Authorize.
- Patrones: Repository (genérico + específicos), Unit of Work, DTOs con mapeo, Options.

**Frontend — React + Vite + TypeScript:**
- **Feature folders**: cada funcionalidad agrupa páginas, componentes, hooks, servicios y tipos.
- **axios central con interceptores** (adjunta el token, maneja 401 global) y **ruta relativa `/api`** + proxy de Vite en desarrollo.
- **La herramienta más simple que cumpla**: Context API antes que Redux/Zustand; APIs nativas del navegador antes que librerías.

**Principios que sobreviven a cualquier cambio de stack:** Clean Architecture, SOLID, inyección de dependencias, feature folders, y **política pura separada de la mecánica de I/O**.

---

## 3. Lo que mejor funcionó en Chunker (replicar)

### 3.1 Funciones puras para la "política"
Aislar el algoritmo/regla de negocio en una función pura, sin I/O, y dejar el servicio solo para cargar/persistir. En Chunker: `Sm2Scheduler` (repaso espaciado), `NoteMarkdownExporter` (exportación), `MarkdownParser` (importación), `IlusionDetector` (señal). Ventajas: se lee como material de estudio, se prueba sin base de datos, y se cambia sin tocar el resto.

### 3.2 Comentarios educativos con doble capa
Cada concepto importante lleva un comentario que explica **QUÉ concepto es** (técnico) y **POR QUÉ está ahí** (del dominio). Ejemplo real:
> *"El límite de 1–3 ítems NO es un capricho de UI: la memoria de trabajo sostiene ~4 elementos. Por eso se valida también en el backend."*

### 3.3 Registrar TODAS las decisiones de alcance
Un apéndice numerado en `CONCEPTOS.md` (Chunker acabó con **42**). Cada una: qué se decidió, la alternativa, y por qué. Evita re-litigar y explica el código raro dentro de 6 meses.

### 3.4 Documentar los bugs, no solo los aciertos
Un bug explicado enseña más que código que funciona. Chunker registró **11 bugs instructivos**, y **todos aparecieron ejecutando, ninguno compilando**. Los más valiosos:
- EF Core: `AsNoTracking` + asociar entidades → INSERT duplicado.
- EF Core: el constructor de un `record` no se traduce dentro de un `GroupBy`.
- EF Core: reemplazar hijos con `Clear()`+`Update()` sobre entidad rastreada → 0 filas.
- React: un efecto que se auto-invalida (estado reseteado que está en sus propias deps).
- **El mejor:** *un campo que se LEE pero que nada ESCRIBE*. "El campo ya existe" ≠ "hay datos en él". Al reutilizar un campo, verifica el ciclo completo: quién lo escribe, no solo quién lo lee. **Solo se detecta usando la app como usuario.**

### 3.5 Los cuatro documentos + el snapshot
- **Aditivos:** README, CONCEPTOS, ARQUITECTURA (con Mermaid), COMANDOS. Nunca se borra; se agrega "Novedades vX.Y".
- **Snapshot:** `ESTADO-DEL-SISTEMA.md` — se **reescribe** cada fase. Es el que alimenta un chat generador de PRDs.
- ⚠️ **Error a no repetir:** el snapshot se quedó viejo durante toda la Fase 5 → el chat de PRDs habría propuesto reconstruir lo hecho. **Actualízalo PRIMERO al cerrar cada fase.**
- ⚠️ **Nunca dos copias del snapshot.** Tuvimos `ESTADO-DEL-SISTEMA.md` y `-V2.md` en desacuerdo; el del nombre "más nuevo" era el viejo.

### 3.6 Datos de prueba identificables y limpiados
Prefijo `[TEST]` y emails `*@test.local`. Limpiar siempre al terminar, **identificando por valor exacto**, nunca por id adivinado. Si los datos no están separados por usuario, una cuenta de prueba ve los datos reales: cuidado extra.

---

## 4. Forma de trabajo (con la cadencia corregida)

### Antes de empezar
- Hacer las **preguntas de aclaración** necesarias. No asumir en silencio decisiones que cambian el alcance.
- Leer el PRD entero y **planificar el agrupamiento** de sub-fases antes de escribir código.

### Pedir autorización antes de
- Elegir **librerías externas** no mencionadas.
- Tomar decisiones que **cambien el alcance**.
- Agregar **features extra**.
- **Tocar la máquina del usuario** (servicios, registro, mover sus datos) o cualquier acción difícil de revertir.
- Al pedir: **dar una recomendación concreta con su justificación**, no un menú.

### Durante la construcción
- **Agrupar las sub-fases** (ver el cambio del inicio): implementar de corrido.
- Estructura → backend → frontend, mostrando avances por el camino (sin parar a verificar cada pieza).
- **Verificar EJECUTANDO al final del grupo**, no solo compilando: API por HTTP + app en el navegador (escritorio y móvil), consola sin errores. Varios bugs solo aparecen ejecutando.
- Al detectar un bug de paso, arreglarlo **y explicarlo**.

### Al terminar el grupo
- **Una** tanda de documentación: snapshot primero, luego los aditivos.
- Limpiar los datos de prueba.
- **Un** checkpoint: resumen de qué se hizo, qué se verificó (con evidencia) y qué quedó fuera a propósito.

---

## 5. Checklist antes de dar por terminada una fase

- [ ] Las capas respetan la dirección de dependencias; `Domain` sin dependencias externas.
- [ ] Lógica de negocio en `Application`; controllers delgados.
- [ ] Migraciones que se aplican solas (o confirmación explícita de que **no** hubo cambio de esquema).
- [ ] Comentarios educativos en cada concepto clave.
- [ ] **Verificado EJECUTANDO**: API + navegador (escritorio y móvil), consola limpia.
- [ ] **`ESTADO-DEL-SISTEMA` actualizado** (¡primero!).
- [ ] "Novedades vX.Y" en los 4 aditivos; decisiones nuevas en CONCEPTOS; bugs en COMANDOS.
- [ ] Datos de prueba limpiados; datos reales intactos.
- [ ] Un solo checkpoint con evidencia, no cinco.

---

## 6. Trampas específicas ya resueltas (si tu stack coincide, ahórratelas)

| Trampa | Solución |
|---|---|
| `sc` en PowerShell es alias de `Set-Content` | Usar `sc.exe`, con espacio tras el `=`: `binPath= "..." start= auto` |
| `launchSettings.json` no se publica → puerto por defecto | Fijar `"Urls"` en `appsettings.json` |
| Un servicio no hereda el directorio de trabajo → no encuentra `appsettings.json` | `ContentRootPath = AppContext.BaseDirectory` |
| Ruta relativa de SQLite en un servicio → base vacía | Ruta **absoluta** en `appsettings.Production.json` |
| El SDK .NET 10 crea `.slnx`, no `.sln` | Usar `dotnet sln Foo.slnx add ...` |
| `dotnet build` falla con el servidor corriendo | Detenerlo antes (bloqueo de archivos) |
| La web no refleja el deploy | `Ctrl+F5` (caché del `index.html`) |
| Screenshots con timeout en páginas con timer | Verificar por DOM/texto (`get_page_text`, `read_page`), más fiable |
| Checkbox React en pruebas automatizadas | Un solo `element.click()` real; los eventos sintéticos no siempre registran |
