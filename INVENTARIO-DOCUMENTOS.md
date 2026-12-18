# 🗂️ INVENTARIO DE DOCUMENTOS

> Qué documento sirve para qué, cuál se **reescribe** y cuál es **aditivo**, y por
> dónde empezar según lo que quieras hacer. Si dudas de dónde escribir algo,
> mira aquí primero.
>
> 🇬🇧 English version: [INVENTARIO-DOCUMENTOS.en.md](INVENTARIO-DOCUMENTOS.en.md)

---

## Los documentos, de un vistazo

| Documento | Para qué | Cómo se mantiene |
|---|---|---|
| [README](README.md) | 🏠 Presentación del proyecto (portafolio): qué hace, cómo está hecho, capturas. | Se actualiza al cambiar algo visible (stack, números, capturas) |
| [GUIA-TECNICA](GUIA-TECNICA.md) | Instalar, levantar y usar la app (era el README hasta dic-2026). | **Aditivo** — se agrega "Novedades vX.Y" |
| [ESTADO-DEL-SISTEMA](ESTADO-DEL-SISTEMA.md) | 📸 El *snapshot*: qué existe HOY. Alimenta al chat generador de PRDs. | **Se reescribe entero** cada fase |
| [CONCEPTOS](CONCEPTOS.md) | Cada concepto, patrón y librería: qué es, dónde se aplicó, por qué y cómo. Material de estudio. | **Aditivo** — se agrega §N y decisiones al apéndice |
| [ARQUITECTURA](ARQUITECTURA.md) | Diagramas (Mermaid) y responsabilidades de cada pieza. | **Aditivo** — secciones 1–9 son el presente; 10+ son historia |
| [COMANDOS](COMANDOS.md) | Todos los comandos, **en el orden en que se ejecutaron**, + los bugs instructivos. | **Aditivo** — se agrega "Fase N" |
| [METODOLOGIA-PROYECTOS](METODOLOGIA-PROYECTOS.md) | Cómo se trabaja en este proyecto (cadencia, cuándo parar, checklist). | Se actualiza al aprender algo del método |
| [CLAUDE.md](CLAUDE.md) | Instrucciones para agentes de IA que trabajen en el repo. | Se actualiza al cambiar una convención |
| `docs/prd/*.md` | Los PRD de cada feature, tal como se especificaron. | **No se tocan** — son el encargo original |

---

## La distinción que más importa: reescribir vs. agregar

**`ESTADO-DEL-SISTEMA.md` se reescribe entero.** Es una foto: si no coincide con
el código, está mal. No lleva historia.

**Los cuatro aditivos nunca se borran.** Llevan la historia: si v1.1 dijo que la
columna se llamaba `Descripcion`, esa frase **se queda**, porque en v1.1 se
llamaba así. Lo nuevo va en una sección nueva.

> ⚠️ **Error a no repetir** (viene de la metodología, §3.5): el snapshot se quedó
> viejo durante toda una fase, y el chat de PRDs habría propuesto reconstruir lo
> ya hecho. **Actualiza el snapshot PRIMERO al cerrar cada fase.**
>
> ⚠️ **Nunca dos copias del snapshot.** Hubo una vez `ESTADO-DEL-SISTEMA.md` y
> `-V2.md` en desacuerdo, y el del nombre "más nuevo" era el viejo.

### Consecuencia práctica para leer los docs viejos

Las **Novedades v1.1–v1.9** de la GUIA-TECNICA y los **Cambios v1.1–v1.5** de ARQUITECTURA
usan los nombres en español de su época, a propósito. La tabla de equivalencias
viejo→nuevo está en [GUIA-TECNICA § Novedades v1.10](GUIA-TECNICA.md#novedades-v110--renombrado-es--en).

---

## Bilingüe: `.md` (español) y `.en.md` (inglés)

Desde v1.10 cada documento tiene su gemelo en inglés.

> ⚠️ **Esto es deuda asumida a conciencia.** Dos copias de un documento divergen —
> es la misma trampa que el snapshot duplicado. **Si tocas un `.md`, toca su
> `.en.md` en el mismo commit.** Si alguna vez no puedes mantener el par, es mejor
> borrar la traducción que dejar dos versiones que se contradicen.

El **código y sus ejemplos están en inglés en ambas versiones**; lo que cambia es
la prosa. Los comentarios dentro del código siguen en español (ver
[ESTADO-DEL-SISTEMA §4](ESTADO-DEL-SISTEMA.md#4-convenciones-de-idioma-v110--importante)).

---

## Por dónde empezar según lo que quieras

| Quiero… | Empieza por |
|---|---|
| **Conocer el proyecto** (portafolio) | [README](README.md) |
| **Usar la app** | [GUIA-TECNICA](GUIA-TECNICA.md) §1–5 |
| **Entender qué existe hoy** (o generar el próximo PRD) | [ESTADO-DEL-SISTEMA](ESTADO-DEL-SISTEMA.md) |
| **Estudiar el código** | [CONCEPTOS](CONCEPTOS.md) → los archivos que cita (llevan comentario educativo en el punto exacto) |
| **Entender cómo encaja todo** | [ARQUITECTURA](ARQUITECTURA.md) §1–9 |
| **Reproducir la construcción** o ver los errores y su corrección | [COMANDOS](COMANDOS.md) |
| **Contribuir con un agente de IA** | [CLAUDE.md](CLAUDE.md) |
| **Saber cómo se trabaja aquí** | [METODOLOGIA-PROYECTOS](METODOLOGIA-PROYECTOS.md) |

---

## Checklist al cerrar una fase

Resumen operativo de la [metodología §5](METODOLOGIA-PROYECTOS.md):

- [ ] **`ESTADO-DEL-SISTEMA` reescrito — ¡primero!** (y su `.en.md`)
- [ ] "Novedades vX.Y" en GUIA-TECNICA · §N nuevo en CONCEPTOS · "Cambios vX.Y" en
      ARQUITECTURA · "Fase N" en COMANDOS
- [ ] Decisiones de alcance nuevas → apéndice de CONCEPTOS
- [ ] Bugs instructivos → COMANDOS (un bug explicado enseña más que código que funciona)
- [ ] Cada `.md` tocado tiene su `.en.md` al día
- [ ] Los enlaces a archivos resuelven y los diagramas Mermaid renderizan
- [ ] Datos de prueba limpiados; datos reales intactos
