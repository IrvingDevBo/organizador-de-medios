using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using MediaOrganizer.Application.Common;
using MediaOrganizer.Application.Interfaces;
using MediaOrganizer.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace MediaOrganizer.Infrastructure.Services;

/// <summary>
/// CONCEPTO: JWT (JSON Web Token).
/// QUÉ: un token firmado con tres partes (header.payload.firma). El payload
/// lleva "claims" (id y email del usuario); la firma HMAC-SHA256 con la clave
/// secreta del servidor garantiza que nadie pueda falsificarlo ni alterarlo.
/// POR QUÉ: permite autenticación SIN estado: el servidor no guarda sesiones;
/// cada request trae el token en el header Authorization y el middleware
/// JwtBearer lo valida matemáticamente.
/// La configuración llega tipada vía IOptions&lt;JwtSettings&gt; (Options Pattern).
/// </summary>
public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtSettings _settings;
    private readonly IWorkspaceRegistry _workspaces;

    public JwtTokenGenerator(IOptions<JwtSettings> options, IWorkspaceRegistry workspaces)
    {
        _settings = options.Value;
        _workspaces = workspaces;
    }

    public (string Token, DateTime ExpiresAt) GenerateToken(User user)
    {
        var claims = new[]
        {
            // "sub" = subject: el identificador del usuario dueño del token
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            // "jti" = id único del token (útil para trazabilidad)
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            // v1.5: el token queda ATADO a su espacio. Sin esto, el token del
            // espacio A podría autenticar en B (ambas BDs suelen tener un
            // usuario con id 1) y las sesiones se cruzarían. La validación
            // del claim está en Program.cs (OnTokenValidated).
            new Claim("workspace", _workspaces.ActiveName)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var credenciales = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expira = DateTime.UtcNow.AddHours(_settings.ExpirationHours);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: expira,
            signingCredentials: credenciales);

        return (new JwtSecurityTokenHandler().WriteToken(token), expira);
    }
}
