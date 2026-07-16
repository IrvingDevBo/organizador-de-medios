import { ActionIcon, Group, Paper, Text, Tooltip } from '@mantine/core';
import { useEffect, useMemo, useRef, useState } from 'react';
import type { CSSProperties } from 'react';
import { listarEtiquetas } from '../lib/itemsApi';
import type { Etiqueta } from '../types';

/**
 * v1.1 — Campo de descripción del PRD "Formato híbrido":
 *  - RF-F01: los #hashtags se RESALTAN mientras escribes. Técnica clásica de
 *    "backdrop": un div detrás del textarea renderiza el mismo texto con los
 *    hashtags coloreados; el textarea encima tiene el texto transparente
 *    (solo se ve su cursor). Ambos comparten fuente y padding exactos para
 *    que las letras coincidan pixel a pixel.
 *  - RF-F03: al teclear `#` aparece autocompletado con las etiquetas
 *    existentes (favorece reutilizar #receta en vez de crear #recetas).
 *  - RF-F04 (PRD dictado): botón de micrófono con la Web Speech API del
 *    navegador (Chrome/Edge). Decir "hashtag receta" o "etiqueta receta"
 *    se convierte en #receta al post-procesar el texto reconocido.
 *    NOTA: Chrome procesa el audio en servidores de Google — el dictado es
 *    la única función que requiere internet (excepción documentada al
 *    principio local-first).
 */

const REGEX_HASHTAG = /#[\p{L}\p{N}_]+/gu;
// "hashtag pollo" o "etiqueta pollo" dictados → "#pollo" (ambas palabras
// disparadoras: decisión tomada sobre la pregunta abierta 1 del PRD)
const REGEX_DICTADO = /\b(?:hashtag|etiqueta)\s+([\p{L}\p{N}_]+)/giu;

// Estilos IDÉNTICOS para textarea y backdrop: si difieren un píxel, el
// resaltado queda desalineado del texto real.
const ESTILO_TEXTO: CSSProperties = {
  fontFamily: "'Segoe UI', system-ui, sans-serif",
  fontSize: 14,
  lineHeight: '1.5',
  padding: 10,
  whiteSpace: 'pre-wrap',
  wordBreak: 'break-word',
  border: 'none',
  margin: 0,
};

interface Props {
  value: string;
  onChange: (v: string) => void;
  minRows?: number;
  placeholder?: string;
}

// Tipado mínimo de la Web Speech API (no viene en los tipos estándar de TS)
interface RecognitionLike {
  lang: string;
  continuous: boolean;
  interimResults: boolean;
  onresult: ((e: { resultIndex: number; results: ArrayLike<ArrayLike<{ transcript: string }> & { isFinal: boolean }> }) => void) | null;
  onend: (() => void) | null;
  onerror: ((e: { error: string }) => void) | null;
  start: () => void;
  stop: () => void;
}

function crearReconocimiento(): RecognitionLike | null {
  const w = window as unknown as Record<string, unknown>;
  const Ctor = (w.SpeechRecognition ?? w.webkitSpeechRecognition) as (new () => RecognitionLike) | undefined;
  return Ctor ? new Ctor() : null;
}

export function DescripcionInput({ value, onChange, minRows = 3, placeholder }: Props) {
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const backdropRef = useRef<HTMLDivElement>(null);
  const recRef = useRef<RecognitionLike | null>(null);

  const [etiquetas, setEtiquetas] = useState<Etiqueta[]>([]);
  const [sugerencias, setSugerencias] = useState<Etiqueta[]>([]);
  const [grabando, setGrabando] = useState(false);
  const [errorVoz, setErrorVoz] = useState('');

  const soportaVoz = useMemo(() => crearReconocimiento() !== null, []);

  useEffect(() => {
    void listarEtiquetas().then(setEtiquetas).catch(() => setEtiquetas([]));
  }, []);

  // Al desmontar, detener cualquier dictado en curso
  useEffect(() => () => recRef.current?.stop(), []);

  /** Fragmentos del texto con los hashtags marcados (para el backdrop). */
  const fragmentos = useMemo(() => {
    const partes: { texto: string; esTag: boolean }[] = [];
    let ultimo = 0;
    for (const m of value.matchAll(REGEX_HASHTAG)) {
      if (m.index! > ultimo) partes.push({ texto: value.slice(ultimo, m.index), esTag: false });
      partes.push({ texto: m[0], esTag: true });
      ultimo = m.index! + m[0].length;
    }
    if (ultimo < value.length) partes.push({ texto: value.slice(ultimo), esTag: false });
    return partes;
  }, [value]);

  /** RF-F03: si el cursor está dentro de un token `#...`, sugerir etiquetas. */
  function actualizarSugerencias() {
    const ta = textareaRef.current;
    if (!ta) return;
    const antes = value.slice(0, ta.selectionStart ?? value.length);
    const m = antes.match(/#([\p{L}\p{N}_]*)$/u);
    if (!m) {
      setSugerencias([]);
      return;
    }
    const escrito = m[1].toLowerCase();
    setSugerencias(
      etiquetas
        .filter((e) => e.nombre.startsWith(escrito) || e.display.toLowerCase().startsWith(escrito))
        .slice(0, 6)
    );
  }

  function insertarSugerencia(e: Etiqueta) {
    const ta = textareaRef.current;
    if (!ta) return;
    const caret = ta.selectionStart ?? value.length;
    const antes = value.slice(0, caret).replace(/#[\p{L}\p{N}_]*$/u, `#${e.display} `);
    onChange(antes + value.slice(caret));
    setSugerencias([]);
    ta.focus();
  }

  /** RF-F04: alterna el dictado por voz. */
  function alternarDictado() {
    setErrorVoz('');
    if (grabando) {
      recRef.current?.stop();
      return;
    }
    const rec = crearReconocimiento();
    if (!rec) return;
    rec.lang = 'es-ES';
    rec.continuous = true;
    rec.interimResults = false;
    rec.onresult = (ev) => {
      let nuevo = '';
      for (let i = ev.resultIndex; i < ev.results.length; i++) {
        const r = ev.results[i];
        if (r.isFinal) nuevo += r[0].transcript;
      }
      if (!nuevo.trim()) return;
      // Post-procesado del PRD: "hashtag receta" → "#receta"
      const procesado = nuevo.replace(REGEX_DICTADO, '#$1').trim();
      onChange((value ? value.trimEnd() + ' ' : '') + procesado);
    };
    rec.onerror = (ev) => {
      setErrorVoz(
        ev.error === 'not-allowed'
          ? 'Permiso de micrófono denegado.'
          : `No se pudo dictar (${ev.error}). ¿Tienes internet? El dictado lo procesa el navegador en línea.`
      );
      setGrabando(false);
    };
    rec.onend = () => setGrabando(false);
    recRef.current = rec;
    rec.start();
    setGrabando(true);
  }

  const alturaMin = minRows * 21 + 20; // línea ~21px + padding

  return (
    <div>
      <Group justify="space-between" mb={4}>
        <Text fz="sm" c="dimmed">
          Descripción (opcional) — usa <b>#etiquetas</b> para poder filtrar después
        </Text>
        {soportaVoz ? (
          <Tooltip label={grabando ? 'Detener dictado' : 'Dictar por voz (di "hashtag receta" para #receta)'}>
            <ActionIcon
              variant={grabando ? 'filled' : 'default'}
              color={grabando ? 'red' : undefined}
              onClick={alternarDictado}
              aria-label="Dictar descripción"
            >
              {grabando ? '⏺' : '🎤'}
            </ActionIcon>
          </Tooltip>
        ) : (
          <Tooltip label="Tu navegador no soporta dictado (usa Chrome o Edge)">
            <ActionIcon variant="default" disabled aria-label="Dictado no disponible">🎤</ActionIcon>
          </Tooltip>
        )}
      </Group>

      {errorVoz && <Text c="red" fz="xs" mb={4}>{errorVoz}</Text>}

      <div style={{ position: 'relative' }}>
        {/* Backdrop: mismo texto, hashtags coloreados, detrás del textarea */}
        <div
          ref={backdropRef}
          aria-hidden
          style={{
            ...ESTILO_TEXTO,
            position: 'absolute',
            inset: 0,
            overflow: 'hidden',
            color: 'var(--mantine-color-text)',
            pointerEvents: 'none',
            borderRadius: 8,
          }}
        >
          {fragmentos.map((f, i) =>
            f.esTag ? (
              <span
                key={i}
                style={{
                  color: 'var(--mantine-color-blue-4)',
                  background: 'rgba(79, 140, 255, 0.15)',
                  borderRadius: 4,
                }}
              >
                {f.texto}
              </span>
            ) : (
              <span key={i}>{f.texto}</span>
            )
          )}
        </div>

        <textarea
          ref={textareaRef}
          value={value}
          placeholder={placeholder ?? 'ej. salteñas de la feria #receta #masa'}
          onChange={(e) => {
            onChange(e.currentTarget.value);
            requestAnimationFrame(actualizarSugerencias);
          }}
          onKeyUp={actualizarSugerencias}
          onClick={actualizarSugerencias}
          onScroll={(e) => {
            // Mantener backdrop y textarea sincronizados al hacer scroll
            if (backdropRef.current) backdropRef.current.scrollTop = e.currentTarget.scrollTop;
          }}
          onBlur={() => setTimeout(() => setSugerencias([]), 150)}
          style={{
            ...ESTILO_TEXTO,
            position: 'relative',
            width: '100%',
            minHeight: alturaMin,
            resize: 'vertical',
            background: 'transparent',
            color: 'transparent', // el texto visible es el del backdrop
            caretColor: 'var(--mantine-color-text)',
            outline: '1px solid var(--mantine-color-dark-4)',
            borderRadius: 8,
            display: 'block',
          }}
        />

        {/* RF-F03: autocompletado de etiquetas existentes */}
        {sugerencias.length > 0 && (
          <Paper
            withBorder
            shadow="md"
            p={4}
            style={{ position: 'absolute', zIndex: 20, top: '100%', left: 0, marginTop: 4 }}
          >
            {sugerencias.map((s) => (
              <Text
                key={s.nombre}
                fz="sm"
                px="sm"
                py={4}
                style={{ cursor: 'pointer', borderRadius: 4 }}
                onMouseDown={(e) => {
                  e.preventDefault(); // que el textarea no pierda el foco antes de insertar
                  insertarSugerencia(s);
                }}
              >
                #{s.display} <Text span c="dimmed" fz="xs">({s.conteo})</Text>
              </Text>
            ))}
          </Paper>
        )}
      </div>
    </div>
  );
}
