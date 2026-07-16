using MediaOrganizer.Application.Common.Exceptions;
using MediaOrganizer.Application.DTOs.Auth;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Entities;
using MediaOrganizer.Domain.Interfaces;

namespace MediaOrganizer.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegistrarAsync(RegisterRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
}

/// <summary>
/// CONCEPTO: Servicio de aplicación + INYECCIÓN DE DEPENDENCIAS por constructor.
/// QUÉ: orquesta el caso de uso de registro/login. Sus dependencias
/// (IUnitOfWork, IPasswordHasher, IJwtTokenGenerator) llegan por el
/// constructor; el contenedor de DI de .NET las resuelve automáticamente.
/// POR QUÉ: el servicio no construye sus dependencias (no hace "new"),
/// solo declara QUÉ necesita. Eso permite sustituirlas en tests y respeta
/// la Inversión de Dependencias: aquí solo se conocen interfaces.
///
/// CONCEPTO: async/await. Toda operación de I/O (BD) es asíncrona para no
/// bloquear el hilo del servidor mientras espera al disco; "await" suspende
/// el método y libera el hilo para atender otras requests.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _jwt;

    public AuthService(IUnitOfWork uow, IPasswordHasher hasher, IJwtTokenGenerator jwt)
    {
        _uow = uow;
        _hasher = hasher;
        _jwt = jwt;
    }

    public async Task<AuthResponse> RegistrarAsync(RegisterRequest request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var existente = await _uow.Usuarios.GetByEmailAsync(email);
        if (existente is not null)
            throw new ConflictException("Ya existe un usuario registrado con ese email.");

        var usuario = new Usuario
        {
            Email = email,
            PasswordHash = _hasher.Hash(request.Password), // nunca texto plano
            FechaRegistro = DateTime.UtcNow
        };

        await _uow.Usuarios.AddAsync(usuario);
        await _uow.SaveChangesAsync();

        var (token, expira) = _jwt.GenerarToken(usuario);
        return new AuthResponse(token, usuario.Email, expira);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var usuario = await _uow.Usuarios.GetByEmailAsync(request.Email.Trim().ToLowerInvariant());

        // Mensaje genérico a propósito: no revelamos si el email existe
        // (buena práctica de seguridad contra enumeración de usuarios).
        if (usuario is null || !_hasher.Verificar(request.Password, usuario.PasswordHash))
            throw new ConflictException("Email o contraseña incorrectos.");

        var (token, expira) = _jwt.GenerarToken(usuario);
        return new AuthResponse(token, usuario.Email, expira);
    }
}
