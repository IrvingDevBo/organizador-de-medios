using System.Text.RegularExpressions;
using MediaOrganizer.Domain.Common;

namespace MediaOrganizer.Application.Common;

/// <summary>
/// Extracción de hashtags de una descripción (RF-F01/F02 del PRD de
/// formato híbrido). Reglas del PRD 4.2: letras, números y guion bajo;
/// el hashtag termina en el primer espacio o signo.
/// </summary>
public static partial class HashtagExtractor
{
    // \p{L} = cualquier letra Unicode (incluye ñ y acentuadas),
    // \p{N} = cualquier dígito. GeneratedRegex: compilada en compile-time.
    [GeneratedRegex(@"#([\p{L}\p{N}_]+)")]
    private static partial Regex HashtagRegex();

    /// <summary>
    /// Devuelve los hashtags del texto como pares (normalizado, display).
    /// "#Receta #rápido #receta" → [("receta","Receta"), ("rapido","rápido")]
    /// — deduplicados por la forma normalizada (RF-F05), conservando como
    /// display la primera forma en que se escribió.
    /// </summary>
    public static List<(string Name, string Display)> Extract(string? text)
    {
        var result = new List<(string, string)>();
        if (string.IsNullOrWhiteSpace(text)) return result;

        var seen = new HashSet<string>();
        foreach (Match m in HashtagRegex().Matches(text))
        {
            var display = m.Groups[1].Value;
            var name = TextNormalizer.Normalize(display);
            if (name.Length > 0 && seen.Add(name))
                result.Add((name, display));
        }
        return result;
    }
}
