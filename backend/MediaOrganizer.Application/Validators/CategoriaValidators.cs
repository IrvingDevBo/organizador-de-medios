using FluentValidation;
using MediaOrganizer.Application.DTOs.Categorias;

namespace MediaOrganizer.Application.Validators;

public class CrearCategoriaValidator : AbstractValidator<CrearCategoriaRequest>
{
    // El nombre se convierte en carpeta física: prohibimos caracteres
    // inválidos para rutas de Windows.
    private static readonly char[] CaracteresInvalidos = Path.GetInvalidFileNameChars();

    public CrearCategoriaValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(80).WithMessage("Máximo 80 caracteres.")
            .Must(n => n == null || n.IndexOfAny(CaracteresInvalidos) < 0)
            .WithMessage("El nombre contiene caracteres no válidos para una carpeta.");
    }
}

public class RenombrarCategoriaValidator : AbstractValidator<RenombrarCategoriaRequest>
{
    private static readonly char[] CaracteresInvalidos = Path.GetInvalidFileNameChars();

    public RenombrarCategoriaValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(80)
            .Must(n => n == null || n.IndexOfAny(CaracteresInvalidos) < 0)
            .WithMessage("El nombre contiene caracteres no válidos para una carpeta.");
    }
}
