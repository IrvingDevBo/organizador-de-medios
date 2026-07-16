# PRD — Feature: Formato híbrido de descripción

**Proyecto:** Organizador Personal de Medios
**Versión del feature:** 1.0
**Estado:** Propuesto
**Depende de:** PRD "Descripción con dictado por voz" (extiende el campo descripción)
**Decisión de diseño:** Opción 5 — híbrido (texto libre + hashtags automáticos + campos estructurados opcionales por fases)

---

## 1. Resumen

Estructurar la descripción de cada elemento en un formato híbrido de tres capas:

1. **Texto libre** dictable por voz (capa principal, siempre presente).
2. **Hashtags inline** (`#receta #pollo`) escritos o dictados dentro del texto, que la app extrae automáticamente y convierte en etiquetas filtrables.
3. **Campos estructurados opcionales** que podrán habilitarse por categoría en el futuro (fase posterior, no en la primera entrega de este feature).

El principio rector: **la estructura nunca frena el flujo del inbox** — todo lo estructurado se deriva de lo que el usuario ya dijo o escribió, o es estrictamente opcional.

---

## 2. Problema

El texto libre puro se vuelve inconsistente con el tiempo y solo permite búsqueda por palabra suelta. Las plantillas rígidas, en cambio, hacen lenta la clasificación y generan campos vacíos. Se necesita un punto medio: estructura suficiente para filtrar bien la biblioteca, sin agregar fricción al momento de clasificar.

---

## 3. Objetivos

1. Que cada descripción genere etiquetas filtrables sin esfuerzo adicional del usuario.
2. Mantener el tiempo de descripción por elemento por debajo de ~10 segundos (igual que texto libre puro).
3. Dejar la puerta abierta a campos por categoría sin rediseñar la base de datos después.

### No-objetivos (de esta fase)
- Implementar los campos estructurados por categoría (se especifican aquí como fase 2, pero no se construyen aún).
- Sugerencia automática de hashtags por IA.
- Jerarquías de etiquetas (`#cocina/postres`).

---

## 4. Experiencia de usuario

### 4.1 Capa 1 — Texto libre
Sin cambios respecto al PRD de dictado por voz: campo multilínea, dictable, editable, opcional.

### 4.2 Capa 2 — Hashtags inline

**Escritura:**
- El usuario escribe `#etiqueta` en cualquier parte del texto. Al teclear `#`, aparece autocompletado con las etiquetas ya existentes (para favorecer la reutilización y evitar `#receta` vs `#recetas`).

**Dictado:**
- Al decir la palabra "hashtag" seguida de una palabra, el post-procesado la convierte: *"pollo al horno hashtag receta hashtag rápido"* → `pollo al horno #receta #rápido`.

**Visualización:**
- Dentro del campo, los hashtags se resaltan visualmente (color distinto).
- Al guardar, la app extrae los hashtags y los registra como etiquetas del elemento; el texto se guarda completo, tal como se escribió.

**Reglas de normalización:**
- Etiquetas en minúsculas, sin acentos para el matching (`#Rápido` = `#rapido`), pero se muestra la forma original más usada.
- Caracteres permitidos: letras, números, guion bajo. El hashtag termina en el primer espacio o signo.
- Editar el texto y quitar un `#tag` quita también la etiqueta del elemento (el texto es la fuente de verdad de los hashtags).

### 4.3 Capa 3 — Campos estructurados por categoría (fase 2, especificación anticipada)
- Cada categoría podrá definir 0–2 campos opcionales (ej. Cocina: "tiempo de preparación"; Trabajo: "acción pendiente").
- Se muestran colapsados/discretos bajo la descripción; ignorarlos no requiere ningún clic.
- No se implementan en esta fase; el esquema de datos ya los contempla para no migrar después.

---

## 5. Requisitos funcionales

| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-F01 | Detección y resaltado de hashtags en el campo de descripción | Must |
| RF-F02 | Extracción y guardado de hashtags como etiquetas al clasificar | Must |
| RF-F03 | Autocompletado de hashtags existentes al teclear `#` | Must |
| RF-F04 | Conversión de "hashtag X" dictado a `#x` | Must |
| RF-F05 | Normalización de etiquetas (minúsculas, sin acentos en el matching) | Must |
| RF-F06 | Re-sincronización de etiquetas al editar la descripción desde la biblioteca | Must |
| RF-F07 | Vista de todas las etiquetas existentes con conteo de uso | Should |
| RF-F08 | Renombrar/fusionar etiquetas globalmente | Could |
| RF-F09 | Esquema de BD preparado para campos por categoría (sin UI aún) | Should |

---

## 6. Cambios en el esquema de datos

```
items
- descripcion  TEXT NULL        (ya existía; guarda el texto completo con los # inline)

etiquetas
- id      INTEGER PK
- nombre  TEXT UNIQUE           -- forma normalizada
- display TEXT                  -- forma mostrada

item_etiquetas
- item_id      INTEGER FK
- etiqueta_id  INTEGER FK
- PK (item_id, etiqueta_id)

-- Fase 2 (creado ahora, sin uso aún):
campos_categoria
- id            INTEGER PK
- categoria_id  INTEGER FK
- nombre        TEXT

item_valores_campo
- item_id   INTEGER FK
- campo_id  INTEGER FK
- valor     TEXT
```

---

## 7. Criterios de aceptación

1. Dicto "salteñas de la feria hashtag receta hashtag masa" y el campo muestra `salteñas de la feria #receta #masa` con los hashtags resaltados.
2. Al clasificar, el elemento queda con las etiquetas `receta` y `masa`.
3. Al teclear `#re` en otro elemento, el autocompletado me ofrece `#receta`.
4. Edito la descripción desde la biblioteca, borro `#masa`, y la etiqueta desaparece del elemento.
5. `#Rápido` y `#rapido` cuentan como la misma etiqueta.

---

## 8. Preguntas abiertas

1. Para el dictado, ¿prefieres la palabra clave "hashtag" o también "etiqueta" como disparador?
2. ¿Las etiquetas deben ser globales (compartidas entre categorías) o por categoría? Propuesta: globales, es más simple y flexible.
