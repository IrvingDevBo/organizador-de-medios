using FluentValidation;
using MediaOrganizer.Application.DTOs.Auth;

namespace MediaOrganizer.Application.Validators;

/// <summary>
/// CONCEPTO: FluentValidation.
/// QUÉ: reglas de validación declarativas y encadenables ("fluent") en
/// clases separadas de los DTOs y controladores.
/// POR QUÉ: mantiene los controladores limpios (Single Responsibility) y
/// las reglas testeables por sí solas. La capa API las registra con
/// auto-validación: si el request es inválido, MVC responde 400 con los
/// errores ANTES de llegar al controlador.
/// </summary>
public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El email es obligatorio.")
            .EmailAddress().WithMessage("El email no tiene un formato válido.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.");
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}
