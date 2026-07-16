namespace MediaOrganizer.Application.DTOs.Auth;

/// <summary>
/// CONCEPTO: DTO (Data Transfer Object) + records de C#.
/// QUÉ: objetos que viajan entre el cliente HTTP y la API, separados de las
/// entidades de dominio.
/// POR QUÉ: nunca exponemos la entidad Usuario (¡contiene PasswordHash!).
/// El DTO define exactamente qué entra y qué sale. Usamos "record" porque
/// son inmutables y con igualdad por valor: ideales para datos de transporte.
/// </summary>
public record RegisterRequest(string Email, string Password);

public record LoginRequest(string Email, string Password);

/// <summary>Respuesta de login/registro: el token JWT y datos básicos del usuario.</summary>
public record AuthResponse(string Token, string Email, DateTime ExpiraEn);
