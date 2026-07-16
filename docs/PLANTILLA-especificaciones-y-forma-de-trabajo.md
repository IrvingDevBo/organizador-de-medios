# 📐 Plantilla de especificaciones y forma de trabajo

**Propósito:** brief reutilizable para arrancar un proyecto nuevo con el mismo stack, el mismo estilo de código educativo, la misma documentación y la misma forma de trabajar que se usó en el "Organizador de Medios".

**Cómo usarla:** copia este archivo al proyecto nuevo, rellena la sección 0 con tu PRD/idea, y entrégalo (junto con tu PRD) al asistente de código como instrucciones iniciales. Si tu nuevo proyecto usa otro stack, cambia la sección 1–2 pero **conserva los principios** (Clean Architecture, SOLID, DI, feature-folder) y las secciones 3–5 tal cual.

---

## 0. Contexto del proyecto — *(rellenar)*

> Pega aquí tu PRD o una descripción del proyecto: qué problema resuelve, usuarios, flujos principales, requisitos funcionales y no funcionales. Todo lo de abajo es *cómo* construirlo; esto es *qué* construir.

`[ describe aquí tu proyecto / adjunta tu PRD ]`

---

## 1. Backend (.NET 8)

- **Arquitectura de microservicio con Clean Architecture**, en capas: **Domain, Application, Infrastructure, API**, usando **controladores MVC/Web API**.
- Aplicar **principios SOLID**, **inyección de dependencias** nativa de .NET, **patrón Repository**, **DTOs con mapeo**, **validación con FluentValidation** y **manejo global de excepciones con middleware**.
- **Base de datos: SQLite con Entity Framework Core** (Code First + migraciones), para que funcione sin instalar nada extra.
- **Autenticación con JWT:** registro, login, endpoints protegidos con `[Authorize]`, y **hash seguro de contraseñas**.
- **Swagger** configurado para probar los endpoints (incluido el botón de autorización con token JWT).

**Reglas de capa (regla de oro):** las dependencias apuntan siempre hacia adentro. Domain no depende de nada; Application depende solo de Domain; Infrastructure implementa las interfaces definidas en Domain/Application; API ensambla todo (composition root). Si un `using` de EF Core o ASP.NET aparece en Domain/Application, algo está mal.

---

## 2. Frontend (React + Vite + TypeScript)

- **Arquitectura basada en features (feature-folder):** cada funcionalidad agrupa sus componentes, hooks, servicios y tipos.
- **Componentes funcionales con hooks**, **custom hooks** para lógica reutilizable, y un **servicio centralizado de API con axios** (con **interceptor** que adjunte el token JWT automáticamente).
- **Manejo de sesión:** contexto de autenticación (login, logout, **rutas protegidas**).
- **Manejo de estado:** recomienda la opción más simple que cubra el proyecto (Context API o Zustand) **y justifica la elección**. Regla práctica: la herramienta más simple que cumpla el requisito.

---

## 3. Comentarios educativos en el código

En cada archivo donde se aplique un concepto importante (inyección de dependencias, generics, patrones de diseño, async/await, interfaces, middleware, hooks, interceptores, etc.), agregar un **comentario breve que explique QUÉ concepto es y POR QUÉ se usa ahí**. El código debe poder leerse como material de estudio, no solo funcionar.

---

## 4. Documentación a entregar

Cuatro documentos, cada uno con un propósito distinto. Los dos primeros son obligatorios; los dos últimos elevan mucho el valor educativo y se recomiendan.

1. **README.md** — requisitos previos, cómo instalar dependencias, cómo levantar backend y frontend paso a paso, cómo crear la base de datos con las migraciones, cómo probar el sistema (incluido cómo obtener y usar el token JWT), y la estructura de carpetas explicada. Al agregar features, **añadir una sección "Novedades vX.Y"** sin borrar lo anterior: explicar qué cambió y por qué.

2. **CONCEPTOS.md** — lista de todos los conceptos y patrones usados (patrones de diseño, generics, SOLID, DI, middleware, JWT, hooks, etc.) y **también cada librería/tecnología elegida**, explicando: qué es, dónde se aplicó (con referencia al archivo), por qué se eligió y cómo usarlo. Incluir un apéndice de "decisiones de alcance" registradas.

3. **ARQUITECTURA.md** *(recomendado)* — diagramas (en Mermaid, que se renderiza en GitHub/VS Code) del backend, del frontend, de cómo se comunican, y del flujo de las operaciones clave; más una explicación en prosa de cada uno. Aclarar de forma honesta **qué tipo de arquitectura es** (p. ej. monolito modular vs. microservicios) y por qué.

4. **COMANDOS.md** *(recomendado)* — todos los comandos de terminal usados para construir el proyecto, en orden, explicando qué hace cada uno, qué significa cada parte de la sintaxis y por qué iba en ese momento. Incluir a propósito los comandos que fallaron y su corrección (enseñan tanto como los que funcionan).

**Regla de oro de la documentación:** al iterar el proyecto, la documentación es **aditiva**. No se borra información anterior: se agrega lo nuevo marcándolo como tal y explicando cómo cambió y por qué.

---

## 5. Forma de trabajo

### Antes de empezar
- Hacer las **preguntas de aclaración** que hagan falta sobre el PRD (ambigüedades, contradicciones, preguntas abiertas). No asumir en silencio decisiones que cambian el alcance.

### Pedir autorización antes de
- **Elegir librerías externas no mencionadas** en estas especificaciones.
- Tomar **decisiones que cambien el alcance** del PRD.
- **Agregar funcionalidades extra** que se consideren útiles.
- (Al pedir autorización, dar una recomendación concreta con su justificación, no solo un menú de opciones.)

### Durante la construcción
- Trabajar de forma **incremental**: primero la estructura del proyecto, luego el backend, luego el frontend, **mostrando avances en cada etapa**.
- **Verificar ejecutando, no solo compilando:** que compile no significa que haga lo correcto. Levantar la app y probar los flujos reales (incluido el navegador para el frontend). Varios bugs solo aparecen al ejecutar.
- Al detectar un caso borde o bug de paso, arreglarlo y **explicarlo**, en línea con el manejo de errores del PRD.

### Seguridad de los datos al probar
- **Nunca dejar datos de prueba** en una base de datos con datos reales: crear datos propios de prueba, identificarlos por su valor exacto (no asumir ids) y **limpiarlos al terminar**.
- Las **acciones "en lote"** sobre datos del usuario se prueban **arrancando y cancelando enseguida** (para verificar la máquina de estados), nunca dejándolas correr enteras.
- Si hay que corregir datos a mano, hacerlo con la app detenida.

### Al terminar
- Entregar **todos los archivos** del proyecto listos para levantar y descargar, y un resumen de qué se hizo, qué se verificó y qué quedó fuera a propósito.

---

## Checklist rápido (para revisar antes de dar por terminado)

- [ ] Las 4 capas del backend respetan la dirección de dependencias.
- [ ] SOLID, Repository, Unit of Work, DTOs con mapeo, FluentValidation, middleware de excepciones.
- [ ] SQLite + EF Core Code First con migraciones que se aplican solas al arrancar.
- [ ] JWT: registro, login, `[Authorize]`, hash seguro; Swagger con botón Authorize.
- [ ] Frontend por features; axios central con interceptor JWT; contexto de auth; rutas protegidas.
- [ ] Elección de manejo de estado **justificada**.
- [ ] Comentarios educativos en cada concepto clave.
- [ ] README, CONCEPTOS (con tecnologías), y —recomendado— ARQUITECTURA y COMANDOS.
- [ ] Documentación aditiva (no se borró lo anterior).
- [ ] Probado ejecutando; datos de prueba limpiados; nada roto.
