namespace MediaOrganizer.Application.Interfaces;

/// <summary>
/// Contrato de hashing de contraseñas. La implementación (PBKDF2 con sal
/// aleatoria) está en Infrastructure. NUNCA se guarda la contraseña en
/// texto plano; el hash es de un solo sentido.
/// </summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verificar(string password, string hash);
}
