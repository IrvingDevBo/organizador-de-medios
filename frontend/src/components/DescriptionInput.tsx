import { ActionIcon, Group, Paper, Text, Tooltip } from '@mantine/core';
import { useEffect, useMemo, useRef, useState } from 'react';
import type { CSSProperties } from 'react';
import { listTags } from '../lib/itemsApi';
import type { Tag } from '../types';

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

const HASHTAG_REGEX = /#[\p{L}\p{N}_]+/gu;
// "hashtag pollo" o "etiqueta pollo" dictados → "#pollo" (ambas palabras
// disparadoras: decisión tomada sobre la pregunta abierta 1 del PRD)
const DICTATION_REGEX = /\b(?:hashtag|etiqueta)\s+([\p{L}\p{N}_]+)/giu;

// Estilos IDÉNTICOS para textarea y backdrop: si difieren un píxel, el
// resaltado queda desalineado del texto real.
const TEXT_STYLE: CSSProperties = {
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

function createRecognition(): RecognitionLike | null {
  const w = window as unknown as Record<string, unknown>;
  const Ctor = (w.SpeechRecognition ?? w.webkitSpeechRecognition) as (new () => RecognitionLike) | undefined;
  return Ctor ? new Ctor() : null;
}

export function DescriptionInput({ value, onChange, minRows = 3, placeholder }: Props) {
  const textareaRef = useRef<HTMLTextAreaElement>(null);
  const backdropRef = useRef<HTMLDivElement>(null);
  const recRef = useRef<RecognitionLike | null>(null);

  const [tags, setTags] = useState<Tag[]>([]);
  const [suggestions, setSuggestions] = useState<Tag[]>([]);
  const [recording, setRecording] = useState(false);
  const [voiceError, setVoiceError] = useState('');

  const supportsVoice = useMemo(() => createRecognition() !== null, []);

  useEffect(() => {
    void listTags().then(setTags).catch(() => setTags([]));
  }, []);

  // Al desmontar, detener cualquier dictado en curso
  useEffect(() => () => recRef.current?.stop(), []);

  /** Fragmentos del texto con los hashtags marcados (para el backdrop). */
  const fragments = useMemo(() => {
    const parts: { text: string; isTag: boolean }[] = [];
    let last = 0;
    for (const m of value.matchAll(HASHTAG_REGEX)) {
      if (m.index! > last) parts.push({ text: value.slice(last, m.index), isTag: false });
      parts.push({ text: m[0], isTag: true });
      last = m.index! + m[0].length;
    }
    if (last < value.length) parts.push({ text: value.slice(last), isTag: false });
    return parts;
  }, [value]);

  /** RF-F03: si el cursor está dentro de un token `#...`, sugerir etiquetas. */
  function updateSuggestions() {
    const ta = textareaRef.current;
    if (!ta) return;
    const before = value.slice(0, ta.selectionStart ?? value.length);
    const m = before.match(/#([\p{L}\p{N}_]*)$/u);
    if (!m) {
      setSuggestions([]);
      return;
    }
    const typed = m[1].toLowerCase();
    setSuggestions(
      tags
        .filter((e) => e.name.startsWith(typed) || e.display.toLowerCase().startsWith(typed))
        .slice(0, 6)
    );
  }

  function insertSuggestion(e: Tag) {
    const ta = textareaRef.current;
    if (!ta) return;
    const caret = ta.selectionStart ?? value.length;
    const before = value.slice(0, caret).replace(/#[\p{L}\p{N}_]*$/u, `#${e.display} `);
    onChange(before + value.slice(caret));
    setSuggestions([]);
    ta.focus();
  }

  /** RF-F04: alterna el dictado por voz. */
  function toggleDictation() {
    setVoiceError('');
    if (recording) {
      recRef.current?.stop();
      return;
    }
    const rec = createRecognition();
    if (!rec) return;
    rec.lang = 'es-ES';
    rec.continuous = true;
    rec.interimResults = false;
    rec.onresult = (ev) => {
      let fresh = '';
      for (let i = ev.resultIndex; i < ev.results.length; i++) {
        const r = ev.results[i];
        if (r.isFinal) fresh += r[0].transcript;
      }
      if (!fresh.trim()) return;
      // Post-procesado del PRD: "hashtag receta" → "#receta"
      const processed = fresh.replace(DICTATION_REGEX, '#$1').trim();
      onChange((value ? value.trimEnd() + ' ' : '') + processed);
    };
    rec.onerror = (ev) => {
      setVoiceError(
        ev.error === 'not-allowed'
          ? 'Permiso de micrófono denegado.'
          : `No se pudo dictar (${ev.error}). ¿Tienes internet? El dictado lo procesa el navegador en línea.`
      );
      setRecording(false);
    };
    rec.onend = () => setRecording(false);
    recRef.current = rec;
    rec.start();
    setRecording(true);
  }

  const minHeight = minRows * 21 + 20; // línea ~21px + padding

  return (
    <div>
      <Group justify="space-between" mb={4}>
        <Text fz="sm" c="dimmed">
          Descripción (opcional) — usa <b>#etiquetas</b> para poder filtrar después
        </Text>
        {supportsVoice ? (
          <Tooltip label={recording ? 'Detener dictado' : 'Dictar por voz (di "hashtag receta" para #receta)'}>
            <ActionIcon
              variant={recording ? 'filled' : 'default'}
              color={recording ? 'red' : undefined}
              onClick={toggleDictation}
              aria-label="Dictar descripción"
            >
              {recording ? '⏺' : '🎤'}
            </ActionIcon>
          </Tooltip>
        ) : (
          <Tooltip label="Tu navegador no soporta dictado (usa Chrome o Edge)">
            <ActionIcon variant="default" disabled aria-label="Dictado no disponible">🎤</ActionIcon>
          </Tooltip>
        )}
      </Group>

      {voiceError && <Text c="red" fz="xs" mb={4}>{voiceError}</Text>}

      <div style={{ position: 'relative' }}>
        {/* Backdrop: mismo texto, hashtags coloreados, detrás del textarea */}
        <div
          ref={backdropRef}
          aria-hidden
          style={{
            ...TEXT_STYLE,
            position: 'absolute',
            inset: 0,
            overflow: 'hidden',
            color: 'var(--mantine-color-text)',
            pointerEvents: 'none',
            borderRadius: 8,
          }}
        >
          {fragments.map((f, i) =>
            f.isTag ? (
              <span
                key={i}
                style={{
                  color: 'var(--mantine-color-blue-4)',
                  background: 'rgba(79, 140, 255, 0.15)',
                  borderRadius: 4,
                }}
              >
                {f.text}
              </span>
            ) : (
              <span key={i}>{f.text}</span>
            )
          )}
        </div>

        <textarea
          ref={textareaRef}
          value={value}
          placeholder={placeholder ?? 'ej. salteñas de la feria #receta #masa'}
          onChange={(e) => {
            onChange(e.currentTarget.value);
            requestAnimationFrame(updateSuggestions);
          }}
          onKeyUp={updateSuggestions}
          onClick={updateSuggestions}
          onScroll={(e) => {
            // Mantener backdrop y textarea sincronizados al hacer scroll
            if (backdropRef.current) backdropRef.current.scrollTop = e.currentTarget.scrollTop;
          }}
          onBlur={() => setTimeout(() => setSuggestions([]), 150)}
          style={{
            ...TEXT_STYLE,
            position: 'relative',
            width: '100%',
            minHeight: minHeight,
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
        {suggestions.length > 0 && (
          <Paper
            withBorder
            shadow="md"
            p={4}
            style={{ position: 'absolute', zIndex: 20, top: '100%', left: 0, marginTop: 4 }}
          >
            {suggestions.map((s) => (
              <Text
                key={s.name}
                fz="sm"
                px="sm"
                py={4}
                style={{ cursor: 'pointer', borderRadius: 4 }}
                onMouseDown={(e) => {
                  e.preventDefault(); // que el textarea no pierda el foco antes de insertar
                  insertSuggestion(s);
                }}
              >
                #{s.display} <Text span c="dimmed" fz="xs">({s.count})</Text>
              </Text>
            ))}
          </Paper>
        )}
      </div>
    </div>
  );
}
