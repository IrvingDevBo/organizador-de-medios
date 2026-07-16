namespace MediaOrganizer.Domain.Entities;

/// <summary>
/// CONCEPTO: Entidad de dominio (POCO — Plain Old CLR Object).
/// POR QUÉ: representa al usuario autenticable. Nunca guardamos la
/// contraseña en texto plano: solo su hash (ver PasswordHasher en
/// Infrastructure). La entidad no sabe nada de EF Core ni de JWT.
/// </summary>
public class Usuario
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime FechaRegistro { get; set; }
}
