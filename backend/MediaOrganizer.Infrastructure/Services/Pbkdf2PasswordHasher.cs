using System.Security.Cryptography;
using MediaOrganizer.Application.Interfaces;

namespace MediaOrganizer.Infrastructure.Services;

/// <summary>
/// CONCEPTO: hashing seguro de contraseñas con PBKDF2 (built-in de .NET,
/// sin librerías externas).
/// QUÉ: en lugar de guardar la contraseña, guardamos el resultado de
/// aplicarle 100.000 iteraciones de SHA-256 con una SAL aleatoria única.
/// POR QUÉ:
///  - Hash de un solo sentido: ni el administrador puede recuperar la clave.
///  - La sal aleatoria hace inútiles las "rainbow tables" (dos usuarios con
///    la misma contraseña tienen hashes distintos).
///  - Las iteraciones encarecen los ataques de fuerza bruta.
/// Formato almacenado: {iteraciones}.{salBase64}.{hashBase64} — lo que se
/// guarda es el VALOR de las iteraciones, no el nombre de la constante: los
/// hashes existentes siguen validando aunque el código se renombre.
/// </summary>
public class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iterations = 100_000;
    private const int SaltSize = 16;  // 128 bits
    private const int HashSize = 32;  // 256 bits

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string storedHash)
    {
        var parts = storedHash.Split('.');
        if (parts.Length != 3) return false;

        var iterations = int.Parse(parts[0]);
        var salt = Convert.FromBase64String(parts[1]);
        var expectedHash = Convert.FromBase64String(parts[2]);

        var computedHash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, iterations, HashAlgorithmName.SHA256, expectedHash.Length);

        // Comparación en tiempo constante: evita "timing attacks"
        return CryptographicOperations.FixedTimeEquals(computedHash, expectedHash);
    }
}
