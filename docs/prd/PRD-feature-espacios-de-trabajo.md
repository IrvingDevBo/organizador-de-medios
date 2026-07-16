# PRD — Feature: Espacios de trabajo (múltiples bibliotecas con selector al entrar)

**Proyecto:** Organizador Personal de Medios
**Versión del feature:** 2.0 (v1.5 del producto)
**Estado:** Propuesto
**Depende de:** Configuración de rutas (RF-01) y del hecho de que la BD es un solo archivo SQLite (PRD principal, sección 9)

> **Nota de revisión:** la versión 1.0 de este PRD proponía elegir la BD al arrancar el backend (variable de entorno + lanzadores `.bat`). Tras revisión con el usuario se rediseñó: los espacios se **eligen en la pantalla de login, antes de ingresar credenciales**, y se crean/renombran/cambian desde la propia app, sin reiniciar nada. Los `.bat` y las variables de entorno quedan descartados como mecanismo principal.

---

## 1. Resumen

Permitir tener **varias bibliotecas independientes** ("espacios de trabajo") con los mismos features: cada espacio es **un archivo `.db` propio + su propio par de carpetas inbox/organizado + sus propias categorías, etiquetas y usuario**.

**El flujo central (decidido por el usuario):** al abrir la app, en la pantalla de login, **primero se elige el espacio** (desplegable con la lista, o "+ Nuevo espacio"), **después se ingresan las credenciales de ese espacio**, y recién entonces se entra. Dentro de la app, el espacio activo es siempre visible en la barra superior; cambiar de espacio desde ahí te lleva al login del espacio destino. Todo sin reiniciar el backend: la conexión a la BD se resuelve dinámicamente. Un registro `espacios.json`, administrado por la app, lista los espacios y recuerda el activo.

**Principio rector:** un espacio = un `.db` + sus carpetas + su usuario. Nada se comparte entre espacios salvo la app y las herramientas (`tools/`).

---

## 2. Problema

El usuario quiere usar los mismos features con **otros videos y otra data** (ej. "Personal" y "Trabajo"). Hoy la app soporta una sola BD fijada en `appsettings.json`: cambiarla exige editar archivos y reiniciar, no hay forma de crear/nombrar espacios desde la app, y nada en pantalla dice qué biblioteca está activa — con dos espacios, entrar o clasificar en el equivocado sería fácil.

---

## 3. Objetivos

1. **Elegir el espacio ANTES de loguearse:** seleccionar ambiente → credenciales → entrar.
2. Crear un espacio nuevo **desde la UI** poniéndole nombre; la BD se crea sola con todas las migraciones.
3. **Ver siempre** el espacio activo dentro de la app, y poder cambiar desde ahí (pasando por el login del destino).
4. Aislamiento total por espacio: BD, carpetas, categorías, etiquetas, usuario y configuración propios.
5. Proteger contra el error clásico: **carpetas compartidas entre espacios** (advertir y sugerir alternativa).

### No-objetivos (de esta versión)
- Correr **dos espacios a la vez**.
- Mover/copiar contenido **entre** espacios.
- Usuarios compartidos o sesión única entre espacios (cada `.db` registra el suyo).
- Eliminar espacios desde la UI con borrado del `.db` (v1: solo quitar de la lista; el archivo se borra a mano — nada destructivo automático).

---

## 4. Experiencia de usuario

### 4.1 Elegir espacio al entrar (flujo central)
1. Al abrir la app, la pantalla de **login** muestra arriba un **selector de espacio**: la lista de espacios existentes (con el último usado preseleccionado) y la opción **"+ Nuevo espacio"**.
2. El usuario elige el espacio → la app lo **activa** (cambia la conexión a esa BD, aplicando migraciones pendientes si las hay).
3. Recién entonces ingresa **las credenciales de ese espacio** y entra. Si el espacio es nuevo (BD recién creada), el flujo ofrece **registrarse**.
4. Tras entrar por primera vez a un espacio nuevo: configurar sus rutas (flujo de primer arranque ya existente).

### 4.2 Dentro de la app
- La **barra superior** muestra el espacio activo (ej. "📁 Organizador · **Trabajo**"), con badge de color distintivo cuando no es el default. El **título de la pestaña** también lo incluye.
- **Cambiar de espacio desde la barra:** clic en el nombre → lista de espacios → elegir otro → confirmación → la app activa el espacio destino y **te lleva a su login** (cada espacio tiene su propio usuario; la sesión anterior no aplica).
- **Bloqueo de seguridad:** no se puede cambiar de espacio con una **descarga o lote de fechas en curso** (mensaje claro: terminar o cancelar primero).

### 4.3 Crear, renombrar y quitar espacios
- **Crear** (desde el login o desde la barra): se pide solo el **nombre** (ej. "Trabajo"); la app deriva y crea `espacios/trabajo.db` con todas las migraciones, lo activa y ofrece el registro.
- **Renombrar:** cambia el nombre en el registro; el archivo `.db` no se toca.
- **Quitar de la lista:** el espacio deja de aparecer, pero su `.db` y sus carpetas quedan **intactos** en disco (recuperable re-agregándolo; nada destructivo).

### 4.4 Carpetas por espacio, con salvaguarda (decisión del usuario)
- La configuración de rutas (inbox/organizado/para-eliminar) **vive dentro de cada `.db`**: cada espacio tiene la suya por construcción.
- Al guardar configuración, la app deja un marcador `.organizador-espacio` (archivo de texto con el nombre del espacio) dentro del inbox y del organizado. Si la carpeta que intentas usar **pertenece a otro espacio**:
  - **Advierte**: *"Esta carpeta la está usando el espacio 'Personal'."*
  - **Permite continuar** si confirmas explícitamente, y
  - **Sugiere crear otra carpeta**, proponiendo una ruta alternativa (ej. `D:\MediosTrabajo\Inbox`).

---

## 5. Requisitos funcionales

| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-E01 | Registro `espacios.json` administrado por la app: espacios (nombre + archivo .db) y espacio activo | Must |
| RF-E02 | Primer arranque sin registro: se crea con el espacio "Personal" apuntando a la BD actual (compatibilidad total) | Must |
| RF-E03 | Selector de espacio EN el login, antes de las credenciales, con el último usado preseleccionado | Must |
| RF-E04 | Activar un espacio cambia la conexión en caliente (sin reiniciar backend) y aplica migraciones a la BD destino | Must |
| RF-E05 | Crear espacio desde la UI con nombre; BD nueva automática; activación inmediata + flujo de registro | Must |
| RF-E06 | Espacio activo visible en barra superior (badge fuera del default) y en el título de la pestaña | Must |
| RF-E07 | Cambiar de espacio desde la barra lleva al login del espacio destino (sesiones no cruzan espacios) | Must |
| RF-E08 | Bloquear el cambio de espacio con descarga o lote en curso, con mensaje claro | Must |
| RF-E09 | Marcador `.organizador-espacio`: advertir si la carpeta es de otro espacio + permitir continuar + sugerir otra carpeta | Must |
| RF-E10 | Renombrar espacio desde la UI | Should |
| RF-E11 | Quitar espacio de la lista SIN borrar su .db ni sus carpetas | Should |
| RF-E12 | Endpoints de espacios (listar/activar/crear) accesibles sin token — el login los necesita antes de autenticar | Must |

---

## 6. Consideraciones técnicas

- **Conexión dinámica (el corazón del feature):** hoy la cadena de conexión se fija una vez en `AddInfrastructure(...)`. Cambia a resolución **por petición**: el `DbContext` (Scoped) se configura con `AddDbContext((serviceProvider, options) => ...)` leyendo la conexión de un `IEspacioActual` (singleton, respaldado por `espacios.json`). Activar un espacio = actualizar ese estado + `Database.Migrate()` sobre la BD destino; las peticiones siguientes ya van a la nueva BD.
- **Seguridad del cambio:** los endpoints de espacios son anónimos (RF-E12) pero **solo** administran el registro; los datos siguen protegidos por JWT por espacio. Como el usuario vive en cada BD, un token del espacio A no autentica en B (el sub no existe allí) → 401 → el interceptor del frontend ya redirige al login: la separación de sesiones sale casi gratis, pero se fuerza además el logout local al cambiar (UX explícita del flujo 4.2).
- **Servicios singleton con estado** (descargas, lote de fechas): abren scopes por operación; un cambio de espacio a mitad de una descarga escribiría en la BD equivocada — por eso RF-E08 bloquea el cambio mientras estén activos.
- **Registro:** `espacios.json` junto a la API (`{ activo, espacios: [{ nombre, archivo }] }`), creado en el primer arranque desde la conexión de `appsettings.json` (que pasa a ser solo el *seed*). BDs nuevas en `backend/MediaOrganizer.API/espacios/`.
- **Controlador nuevo** `EspaciosController`: `GET /api/espacios` (lista + activo), `POST /api/espacios` (crear), `POST /api/espacios/activar`, `PUT /api/espacios/{nombre}` (renombrar), `DELETE /api/espacios/{nombre}` (quitar de la lista).
- **Frontend:** selector (Select de Mantine) en `LoginPage` + nombre/menú en `Layout`; "+ Nuevo espacio" con modal de nombre; al activar → limpiar token local y recargar. El backfill de URLs y la limpieza de temporales del arranque se re-ejecutan al activar un espacio (son idempotentes).
- **Marcador (RF-E09):** verificación en `ConfiguracionService.GuardarAsync`; la advertencia viaja como respuesta (no excepción) para permitir el "continuar de todos modos" con un segundo request confirmado.
- **Respaldo:** cada espacio se respalda copiando su `.db` (+ sus carpetas de medios), igual que siempre.
- **Documentación aditiva:** README "Novedades v1.5" (el flujo elegir espacio → login → entrar, crear espacios, primer ingreso), CONCEPTOS (conexión dinámica por request; estado de app vs estado de BD), ARQUITECTURA (diagrama del espacio activo y el flujo de login), COMANDOS (nada nuevo esperado).

---

## 7. Criterios de aceptación

1. Abro la app: el login muestra el selector con "Personal" preseleccionado. Pulso "+ Nuevo espacio", lo llamo "Trabajo": la app crea `espacios/trabajo.db`, lo activa, **me registro en ese espacio**, configuro `D:\MediosTrabajo\...` y clasifico videos con **todos** los features (etiquetas, búsqueda, descarga, fechas, papelera propia).
2. Cierro sesión, en el login elijo "Personal", meto **mis credenciales de Personal** y entro: mi biblioteca original está intacta; nada de "Trabajo" se mezcla (ni items, ni categorías, ni etiquetas, ni configuración).
3. Dentro de "Personal", cambio a "Trabajo" desde la barra superior: la app me lleva al login de "Trabajo" y solo entro con sus credenciales.
4. Si configuro en "Trabajo" el mismo inbox de "Personal", la app me advierte nombrando al dueño, me deja continuar solo si confirmo, y me sugiere una carpeta alternativa.
5. Con una descarga en curso, el cambio de espacio se bloquea con un mensaje claro.
6. Renombro "Trabajo" a "Empleo" y todo sigue funcionando; quito un espacio de la lista y su `.db` sigue en disco.
7. Arrancar la app recién actualizada, sin `espacios.json`, funciona exactamente como hoy (espacio "Personal" con la BD actual, login directo).

---

## 8. Preguntas abiertas

1. Al crear un espacio, ¿elegir también la ubicación del `.db` o siempre en `espacios/`? (Propuesto: siempre en `espacios/`, más simple.)
2. ¿El selector del login debe mostrar cuántos items tiene cada espacio? (Requiere abrir cada BD al listar; propuesto: no en v1.)

---

## 9. Decisiones ya tomadas (consultadas)

- **Flujo de entrada:** elegir espacio EN el login → credenciales del espacio → entrar (decidido por el usuario).
- **Selector en la app, en caliente:** crear/nombrar/ver/cambiar espacios desde la UI; sin `.bat` ni variables de entorno.
- **Carpetas compartidas:** advertir nombrando al espacio dueño + permitir continuar con confirmación + sugerir crear otra carpeta.
- **Nada destructivo:** quitar un espacio nunca borra su `.db` ni sus carpetas.
