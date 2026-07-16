import { Rating } from '@mantine/core';

/**
 * Envoltorio delgado sobre el componente Rating de Mantine.
 * QUÉ: adapta la API de Mantine (0 = sin calificar) a la del resto de la app
 * (null = sin calificar, valores 1..5).
 * POR QUÉ mantenerlo: el resto del código ya usa <StarRating valor onChange/>;
 * así el cambio a Mantine no toca inbox, links ni biblioteca (encapsulación).
 * Un clic en la estrella ya marcada la limpia (calificación opcional, PRD 6.2).
 */
interface Props {
  valor: number | null;
  onChange?: (valor: number | null) => void;
  soloLectura?: boolean;
}

export function StarRating({ valor, onChange, soloLectura = false }: Props) {
  return (
    <Rating
      value={valor ?? 0}
      readOnly={soloLectura}
      onChange={(v) => onChange?.(v === 0 ? null : v)}
    />
  );
}
