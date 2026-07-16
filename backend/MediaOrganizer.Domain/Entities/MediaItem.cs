using MediaOrganizer.Domain.Enums;

namespace MediaOrganizer.Domain.Entities;

/// <summary>
/// Entidad central del sistema: un elemento del inbox o de la biblioteca.
/// Sigue el esquema del PRD 10.1. Las propiedades anulables (RutaActual,
/// Url, CategoriaId, Estrellas) modelan que un video tiene ruta pero no URL,
/// un link tiene URL pero no ruta, y que categoría/estrellas solo existen
/// después de clasificar.
/// </summary>
public class MediaItem
{
    public int Id { get; set; }
    public TipoItem Tipo { get; set; }

    /// <summary>Nombre de archivo o título del link.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Ruta absoluta actual en disco. Solo para archivos.</summary>
    public string? RutaActual { get; set; }

    /// <summary>URL original. Solo para links.</summary>
    public string? Url { get; set; }

    public int? CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    /// <summary>Calificación 1..5, opcional (PRD 6.2).</summary>
    public int? Estrellas { get; set; }

    public EstadoItem Estado { get; set; }
    public DateTime FechaIngreso { get; set; }
    public DateTime? FechaClasificacion { get; set; }

    // ─── v1.1: PRD "Formato híbrido de descripción" ───

    /// <summary>
    /// Texto libre del usuario, con los hashtags inline tal como los
    /// escribió/dictó ("salteñas de la feria #receta #masa"). El texto es
    /// la FUENTE DE VERDAD de los hashtags: al editarlo se re-sincronizan
    /// las etiquetas (RF-F06).
    /// </summary>
    public string? Descripcion { get; set; }

    /// <summary>
    /// Columnas "sombra" normalizadas (minúsculas, sin acentos) para la
    /// búsqueda insensible a acentos (RF-B02). Las mantiene automáticamente
    /// el DbContext al guardar — nunca se escriben a mano.
    /// </summary>
    public string? DescripcionNormalizada { get; set; }
    public string NombreNormalizado { get; set; } = string.Empty;

    /// <summary>Etiquetas extraídas de la descripción (relación N:M).</summary>
    public ICollection<ItemEtiqueta> ItemEtiquetas { get; set; } = new List<ItemEtiqueta>();

    // ─── v1.1: PRD "Convertir link en video" ───

    /// <summary>
    /// URL original cuando este elemento nació como link y se convirtió en
    /// video (RF-L04). Convención adoptada: al convertir, Url se limpia y
    /// la URL vive SOLO aquí (una sola fuente, como pide el PRD).
    /// </summary>
    public string? UrlOrigen { get; set; }

    // ─── v1.2: PRD "Links duplicados" ───

    /// <summary>
    /// URL normalizada según UrlNormalizador (RF-DUP01/DUP04): la clave de
    /// unicidad de links. Tiene índice UNIQUE en BD como red de seguridad.
    /// Se asigna UNA vez al crear el link (LinkService) y no cambia al
    /// convertirlo en video (la URL sigue siendo la misma en UrlOrigen).
    /// Puede ser null en links antiguos duplicados que el backfill no pudo
    /// completar (esos se resuelven con "Eliminar duplicados").
    /// </summary>
    public string? UrlNormalizada { get; set; }

    // ─── v1.3: PRD "Fecha de publicación de los links" ───

    /// <summary>
    /// Fecha en que el contenido fue publicado ORIGINALMENTE en su plataforma
    /// (RF-FP03). Distinta de FechaIngreso (cuándo entró a la app). Null si no
    /// se ha obtenido o la plataforma no la expone.
    /// </summary>
    public DateTime? FechaPublicacion { get; set; }

    /// <summary>
    /// ¿Ya intentamos obtener la fecha de publicación? (RF-FP07). Evita
    /// reintentar en el lote los links cuya plataforma no da fecha. Los
    /// fallos de red NO la marcan, para poder reintentarlos.
    /// </summary>
    public bool FechaPublicacionConsultada { get; set; }
}
