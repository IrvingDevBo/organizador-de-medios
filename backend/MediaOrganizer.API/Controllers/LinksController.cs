using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.DTOs.Links;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>RF-09/RF-10: ingreso de links y cola de pendientes.</summary>
[ApiController]
[Route("api/links")]
[Authorize]
public class LinksController : ControllerBase
{
    private readonly ILinkService _service;
    private readonly ILinkPreviewService _preview;

    public LinksController(ILinkService service, ILinkPreviewService preview)
    {
        _service = service;
        _preview = preview;
    }

    /// <summary>
    /// Recibe texto libre (URLs pegadas o contenido de un export .txt de
    /// WhatsApp), extrae las URLs con regex y las agrega al inbox.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<AddLinksResponse>> AddLinks(AddLinksRequest request) =>
        Ok(await _service.AddLinksAsync(request));

    [HttpGet("pending")]
    public async Task<ActionResult<List<MediaItemDto>>> Pending() =>
        Ok(await _service.ListPendingAsync());

    // ─── v1.2: PRD "Links duplicados" ───

    /// <summary>Conteo previo para la confirmación (RF-DUP06): cuántos duplicados hay.</summary>
    [HttpGet("duplicates")]
    public async Task<ActionResult<DuplicatesPreviewDto>> ContarDuplicates() =>
        Ok(await _service.CountDuplicatesAsync());

    /// <summary>
    /// Limpieza bajo demanda (RF-DUP05, decisión: solo con botón, nunca
    /// automática): conserva el más antiguo de cada grupo y traslada los
    /// datos parciales (RF-DUP07).
    /// </summary>
    [HttpPost("remove-duplicates")]
    public async Task<ActionResult<DuplicatesCleanupDto>> EliminarDuplicates() =>
        Ok(await _service.RemoveDuplicatesAsync());

    // ─── v1.11: PRD "Previsualización de links" ───

    /// <summary>
    /// Previsualiza el link sin abrirlo (RF C1–C4): miniatura, título,
    /// duración, canal y disponibilidad. La consulta tarda 2–5 s la primera
    /// vez; las siguientes salen del caché en memoria (C6).
    ///
    /// CONCEPTO: CancellationToken como parámetro de acción. ASP.NET lo
    /// rellena solo con el token del request y lo CANCELA si el navegador
    /// aborta la llamada — que es justo lo que hace el frontend cuando el
    /// usuario avanza al siguiente item del inbox. Así, un yt-dlp lanzado
    /// contra un sitio lento se mata en vez de seguir consultando de gratis.
    /// </summary>
    [HttpGet("{id:int}/preview")]
    public async Task<ActionResult<LinkPreviewDto>> Preview(int id, CancellationToken ct) =>
        Ok(await _preview.GetPreviewAsync(id, ct));
}
