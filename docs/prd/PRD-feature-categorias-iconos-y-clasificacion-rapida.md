# PRD — Feature: Categorías como iconos + clasificación rápida

**Proyecto:** Organizador Personal de Medios
**Versión del feature:** 1.0 (v1.8 del producto)
**Estado:** Propuesto (en implementación)
**Depende de:** Clasificación del inbox (RF-05) y CRUD de categorías (RF-08)

---

## 1. Resumen

Reemplazar el combobox de categorías del panel de clasificar por **botones-icono** (emoji + nombre), y agregar un modo **"Clasificación rápida"**: con el toggle activo, si el elemento actual es un **video**, tocar un botón de categoría lo clasifica **al instante** (sin pedir estrellas ni descripción). Para no-videos el modo rápido no aplica y se usa el flujo normal. Cada categoría gana un **emoji propio** (elegible al crear/editar), y los botones se ordenan **alfabéticamente** por defecto, con un control para cambiar a "más usadas primero".

---

## 2. Problema

El combobox obliga a: abrir el desplegable, buscar la categoría en una lista, seleccionarla, y luego pulsar "Clasificar". Para un flujo de revisión rápido (decenas de videos por sesión) son demasiados pasos y demasiado apuntar-y-leer. Botones fijos con icono permiten reconocer la categoría de un vistazo y desarrollar memoria muscular; y para el caso más común (videos que solo necesitan categoría), un clic debería bastar.

---

## 3. Objetivos

1. Clasificar un video con **un solo clic** cuando no requiere estrellas ni descripción.
2. Reconocer cada categoría de un vistazo (emoji + nombre) y en posición estable.
3. No romper el flujo normal (con estrellas/descripción) ni el manejo de imágenes/links.

### No-objetivos
- Reordenar categorías arrastrando (drag-and-drop).
- Modo rápido para imágenes o links (por diseño: solo video).
- Iconos personalizados subidos por el usuario (solo emoji en v1).

---

## 4. Experiencia de usuario

### 4.1 Botones-icono de categoría
- El combobox se reemplaza por una grilla de **botones**: cada uno muestra **emoji + nombre** de la categoría (el emoji se asigna al crear/editar; default 📁). Tooltip con el nombre al pasar el mouse.
- **Modo normal:** clic en un botón lo deja **seleccionado** (resaltado) hasta que pulsas **Clasificar**. Idéntico al comportamiento actual, solo cambia la presentación.

### 4.2 Toggle "Clasificación rápida"
- Un switch en el panel de clasificar.
- **Solo es modificable cuando el elemento actual es un video del inbox** (deshabilitado con tooltip explicativo en cualquier otro caso). Su estado se recuerda entre elementos y sesiones.
- **Con el toggle activo y el elemento es un video:** tocar un botón de categoría **clasifica al instante** (mueve el archivo, avanza al siguiente) sin esperar estrellas ni descripción. Si el usuario puso estrellas/descripción antes, se guardan; si no, van vacías.
- **Si el elemento no es un video** (imagen/link/otro): el modo rápido **no aplica**; el toggle se ve en solo lectura y se usa el **flujo normal** (seleccionar categoría → Clasificar).

### 4.3 Orden de los botones
- **Por defecto: alfabético** (posición estable = memoria muscular al clasificar rápido).
- Un **control de orden** permite cambiar a **"más usadas primero"** (por cantidad de elementos ya clasificados). La preferencia se recuerda.

### 4.4 Emoji por categoría (gestión)
- En la página de Categorías, al crear o editar una categoría se elige su emoji desde un **selector** (paleta de emojis comunes + opción "sin icono"). El emoji se muestra junto al nombre en la lista.

---

## 5. Requisitos funcionales

| ID | Requisito | Prioridad |
|----|-----------|-----------|
| RF-IC01 | Emoji opcional por categoría, elegible al crear/editar (campo nuevo en BD) | Must |
| RF-IC02 | Panel de clasificar: botones-icono (emoji + nombre) en vez del combobox | Must |
| RF-IC03 | Modo normal: clic selecciona la categoría hasta pulsar Clasificar | Must |
| RF-IC04 | Toggle "Clasificación rápida", solo modificable con un video en pantalla; estado recordado | Must |
| RF-IC05 | Rápido + video: clic en categoría clasifica al instante (sin estrellas/descripción) | Must |
| RF-IC06 | No-video: modo rápido inactivo (solo lectura), flujo normal | Must |
| RF-IC07 | Orden alfabético por defecto + control para "más usadas primero"; preferencia recordada | Must |
| RF-IC08 | Selector de emoji en la gestión de categorías (paleta + "sin icono") | Should |

---

## 6. Consideraciones técnicas

- **Esquema:** `Categoria.Icono TEXT NULL` (una migración). Mapea a `CategoriaDto.Icono`; `CrearCategoriaRequest`/`RenombrarCategoriaRequest` aceptan `Icono` opcional.
- **"Más usadas":** usa el `CantidadItems` que ya devuelve `CategoriaDto` — cero backend nuevo. Alfabético y este son los dos únicos órdenes (RF-IC07); "último usado" se descartó por romper la memoria muscular (decisión consultada).
- **Preferencias de UI (toggle rápido + orden):** son estado de *interfaz*, no de negocio → `localStorage` (por navegador), no BD.
- **Clasificación rápida = mismo endpoint** `POST /items/{id}/clasificar` que ya existe; el cambio es solo de UX (se dispara al clic en categoría en vez de esperar el botón). Sin cambios en la lógica de movimiento atómico.
- **Selector de emoji:** paleta curada dependency-free (sin librería de emoji picker), consistente con la política del proyecto.

---

## 7. Criterios de aceptación

1. Creo la categoría "Cocina" y le asigno 🍳; en el panel de clasificar aparece un botón "🍳 Cocina".
2. Con un video en pantalla, activo "Clasificación rápida" y toco "🍳 Cocina": el video se mueve a esa carpeta y la app avanza al siguiente, sin pedir estrellas ni descripción.
3. Con el modo rápido activo pero viendo una imagen, el toggle está en solo lectura y clasificar la imagen sigue el flujo normal (seleccionar + Clasificar).
4. El toggle solo se puede cambiar cuando hay un video en pantalla.
5. Los botones salen alfabéticos; cambio el orden a "más usadas" y las de más elementos suben; la preferencia se mantiene al recargar.

---

## 8. Decisiones ya tomadas (consultadas)

- **Iconos:** emoji asignable por categoría (no solo el nombre).
- **Orden:** alfabético por defecto + control para "más usadas"; "último usado" descartado (rompe la memoria muscular).
