using MediaOrganizer.Application.DTOs.Auth;
using MediaOrganizer.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediaOrganizer.API.Controllers;

/// <summary>
/// CONCEPTO: Controlador Web API (patrón MVC) — capa delgada.
/// QUÉ: recibe HTTP, delega en el servicio, devuelve HTTP. Nada de lógica
/// de negocio aquí (Single Responsibility).
/// [AllowAnonymous]: estos son los ÚNICOS endpoints públicos; sin ellos
/// nadie podría obtener un token para usar el resto.
/// </summary>
[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    // Inyección de dependencias por constructor: el contenedor resuelve IAuthService
    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    /// <summary>Registra un usuario y devuelve su token JWT.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request) =>
        Ok(await _auth.RegistrarAsync(request));

    /// <summary>Inicia sesión y devuelve un token JWT.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request) =>
        Ok(await _auth.LoginAsync(request));
}
