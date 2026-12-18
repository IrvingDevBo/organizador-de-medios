# 🗂️ DOCUMENT INVENTORY

> Which document is for what, which one gets **rewritten** and which is
> **additive**, and where to start depending on what you want to do. If you are
> unsure where to write something, look here first.
>
> 🇪🇸 Versión en español: [INVENTARIO-DOCUMENTOS.md](INVENTARIO-DOCUMENTOS.md)

---

## The documents at a glance

| Document | What it is for | How it is maintained |
|---|---|---|
| [README](README.en.md) | 🏠 Project overview (portfolio): what it does, how it is built, screenshots. | Updated when something visible changes (stack, numbers, screenshots) |
| [GUIA-TECNICA](GUIA-TECNICA.en.md) | Install, run and use the app (it was the README until Dec 2026). | **Additive** — a "Novedades vX.Y" section is appended |
| [SYSTEM STATE](ESTADO-DEL-SISTEMA.en.md) | 📸 The *snapshot*: what exists TODAY. Feeds the PRD-generating chat. | **Rewritten in full** every phase |
| [CONCEPTS](CONCEPTOS.en.md) | Every concept, pattern and library: what it is, where it was applied, why and how. Study material. | **Additive** — add §N and decisions to the appendix |
| [ARCHITECTURE](ARQUITECTURA.en.md) | Diagrams (Mermaid) and each piece's responsibility. | **Additive** — sections 1–9 are the present; 10+ are history |
| [COMMANDS](COMANDOS.en.md) | Every command, **in the order they were run**, + the instructive bugs. | **Additive** — add "Fase N" |
| [METODOLOGIA-PROYECTOS](METODOLOGIA-PROYECTOS.md) | How work is done in this project (cadence, when to stop, checklist). Spanish only. | Updated when something about the method is learned |
| [CLAUDE.md](CLAUDE.md) | Instructions for AI agents working in the repo. Spanish only. | Updated when a convention changes |
| `docs/prd/*.md` | Each feature's PRD, exactly as specified. Spanish only. | **Not touched** — they are the original brief |

---

## The distinction that matters most: rewrite vs. append

**`ESTADO-DEL-SISTEMA` is rewritten in full.** It is a photo: if it disagrees with
the code, it is wrong. It carries no history.

**The four additive documents are never deleted.** They carry the history: if v1.1
said the column was called `Descripcion`, that sentence **stays**, because in v1.1
it was called that. New material goes in a new section.

> ⚠️ **Mistake not to repeat** (from the methodology, §3.5): the snapshot went
> stale for a whole phase, and the PRD chat would have proposed rebuilding what
> was already done. **Update the snapshot FIRST when closing each phase.**
>
> ⚠️ **Never two copies of the snapshot.** There was once an
> `ESTADO-DEL-SISTEMA.md` and a `-V2.md` that disagreed, and the one with the
> "newer" name was the old one.

### Practical consequence when reading the older docs

The **Novedades v1.1–v1.9** in the GUIA-TECNICA and the **Cambios v1.1–v1.5** in
ARCHITECTURE use the Spanish names of their time, on purpose. The old→new mapping
table lives in [GUIA-TECNICA § Novedades v1.10](GUIA-TECNICA.en.md#whats-new-in-v110--es--en-rename).

---

## Bilingual: `.md` (Spanish) and `.en.md` (English)

Since v1.10 every document has an English twin.

> ⚠️ **This is knowingly accepted debt.** Two copies of a document drift apart —
> the same trap as the duplicated snapshot. **If you touch a `.md`, touch its
> `.en.md` in the same commit.** If you ever cannot maintain the pair, it is
> better to delete the translation than to leave two versions that contradict
> each other.

**Code and its examples are in English in both versions**; what changes is the
prose. Comments inside the code remain in Spanish (see
[SYSTEM STATE §4](ESTADO-DEL-SISTEMA.en.md#4-language-conventions-v110--important)).

---

## Where to start, depending on what you want

| I want to… | Start with |
|---|---|
| **Get to know the project** (portfolio) | [README](README.en.md) |
| **Use the app** | [GUIA-TECNICA](GUIA-TECNICA.en.md) §1–5 |
| **Understand what exists today** (or generate the next PRD) | [SYSTEM STATE](ESTADO-DEL-SISTEMA.en.md) |
| **Study the code** | [CONCEPTS](CONCEPTOS.en.md) → the files it cites (each has an educational comment at the exact spot) |
| **Understand how it all fits** | [ARCHITECTURE](ARQUITECTURA.en.md) §1–9 |
| **Reproduce the build** or see the mistakes and their fixes | [COMMANDS](COMANDOS.en.md) |
| **Contribute with an AI agent** | [CLAUDE.md](CLAUDE.md) |
| **Know how work is done here** | [METODOLOGIA-PROYECTOS](METODOLOGIA-PROYECTOS.md) |

---

## Checklist when closing a phase

An operational summary of [the methodology §5](METODOLOGIA-PROYECTOS.md):

- [ ] **`ESTADO-DEL-SISTEMA` rewritten — first!** (and its `.en.md`)
- [ ] "Novedades vX.Y" in GUIA-TECNICA · new §N in CONCEPTS · "Cambios vX.Y" in
      ARCHITECTURE · "Fase N" in COMMANDS
- [ ] New scope decisions → CONCEPTS appendix
- [ ] Instructive bugs → COMMANDS (an explained bug teaches more than working code)
- [ ] Every `.md` you touched has its `.en.md` up to date
- [ ] File links resolve and Mermaid diagrams render
- [ ] Test data cleaned up; real data intact
