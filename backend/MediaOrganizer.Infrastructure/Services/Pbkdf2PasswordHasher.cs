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
/// Formato almacenado: {iteraciones}.{salBase64}.{hashBase64}
/// </summary>
public class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iteraciones = 100_000;
    private const int TamanoSal = 16;   // 128 bits
    private const int TamanoHash = 32;  // 256 bits

    public string Hash(string password)
    {
        var sal = RandomNumberGenerator.GetBytes(TamanoSal);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password, sal, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);

        return $"{Iteraciones}.{Convert.ToBase64String(sal)}.{Convert.ToBase64String(hash)}";
    }

    public bool Verificar(string password, string hashAlmacenado)
    {
        var partes = hashAlmacenado.Split('.');
        if (partes.Length != 3) return false;

        var iteraciones = int.Parse(partes[0]);
        var sal = Convert.FromBase64String(partes[1]);
        var hashEsperado = Convert.FromBase64String(partes[2]);

        var hashCalculado = Rfc2898DeriveBytes.Pbkdf2(
            password, sal, iteraciones, HashAlgorithmName.SHA256, hashEsperado.Length);

        // Comparación en tiempo constante: evita "timing attacks"
        return CryptographicOperations.FixedTimeEquals(hashCalculado, hashEsperado);
    }
}
