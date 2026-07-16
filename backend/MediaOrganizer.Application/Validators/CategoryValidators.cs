using FluentValidation;
using MediaOrganizer.Application.DTOs.Categories;

namespace MediaOrganizer.Application.Validators;

public class CreateCategoryValidator : AbstractValidator<CreateCategoryRequest>
{
    // El nombre se convierte en carpeta física: prohibimos caracteres
    // inválidos para rutas de Windows.
    private static readonly char[] CaracteresInvalidos = Path.GetInvalidFileNameChars();

    public CreateCategoryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(80).WithMessage("Máximo 80 caracteres.")
            .Must(n => n == null || n.IndexOfAny(CaracteresInvalidos) < 0)
            .WithMessage("El nombre contiene caracteres no válidos para una carpeta.");
    }
}

public class UpdateCategoryValidator : AbstractValidator<UpdateCategoryRequest>
{
    private static readonly char[] CaracteresInvalidos = Path.GetInvalidFileNameChars();

    public UpdateCategoryValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(80)
            .Must(n => n == null || n.IndexOfAny(CaracteresInvalidos) < 0)
            .WithMessage("El nombre contiene caracteres no válidos para una carpeta.");
    }
}
