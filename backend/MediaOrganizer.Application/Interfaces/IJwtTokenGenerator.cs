using MediaOrganizer.Domain.Entities;

namespace MediaOrganizer.Application.Interfaces;

/// <summary>
/// CONCEPTO: Inversión de Dependencias (la "D" de SOLID).
/// QUÉ: Application define el CONTRATO de generación de tokens; la
/// implementación concreta (System.IdentityModel.Tokens.Jwt) vive en
/// Infrastructure.
/// POR QUÉ: AuthService puede probarse sin firmar tokens reales, y si se
/// cambia la librería JWT solo se toca Infrastructure.
/// </summary>
public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiraEn) GenerarToken(Usuario usuario);
}
