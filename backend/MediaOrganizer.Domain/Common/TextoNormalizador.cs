using System.Globalization;
using System.Text;

namespace MediaOrganizer.Domain.Common;

/// <summary>
/// CONCEPTO: normalización de texto para búsqueda insensible a acentos (RF-B02).
/// QUÉ: convierte "Salteñas Rápidas" en "saltenas rapidas" usando la
/// descomposición Unicode (FormD): cada letra acentuada se separa en
/// letra base + marca diacrítica, y las marcas se descartan.
/// POR QUÉ vive en Domain: es lógica pura sin dependencias, y la necesitan
/// tanto Application (parsear búsquedas y hashtags) como Infrastructure
/// (mantener las columnas normalizadas al guardar). SQLite no sabe quitar
/// acentos en SQL, así que guardamos columnas "sombra" ya normalizadas
/// (decisión del PRD de búsqueda, sección 6).
/// </summary>
public static class TextoNormalizador
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;

        // FormD descompone: "ñ" → "n" + "~", "á" → "a" + "´"
        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);

        foreach (var c in descompuesto)
        {
            // NonSpacingMark = las marcas diacríticas (acentos, tildes, diéresis)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }

        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}
