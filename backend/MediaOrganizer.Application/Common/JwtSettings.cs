namespace MediaOrganizer.Application.Common;

/// <summary>
/// CONCEPTO: Options Pattern de .NET.
/// QUÉ: clase fuertemente tipada que se llena desde appsettings.json
/// (sección "Jwt") y se inyecta con IOptions&lt;JwtSettings&gt;.
/// POR QUÉ: evita leer strings mágicos de configuración por todo el código
/// y centraliza los parámetros del token en un solo lugar tipado.
/// </summary>
public class JwtSettings
{
    public const string Seccion = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpiracionHoras { get; set; } = 8;
}
