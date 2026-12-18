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
            .WithMessage("El nombre contiene caracteres no válidos para una carpeta.")
            .Must(CategoryFolderName.IsSafe)
            .WithMessage("El nombre no puede ser solo puntos ni terminar en punto o espacio.");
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
            .WithMessage("El nombre contiene caracteres no válidos para una carpeta.")
            .Must(CategoryFolderName.IsSafe)
            .WithMessage("El nombre no puede ser solo puntos ni terminar en punto o espacio.");
    }
}

/// <summary>
/// Reglas extra para que el nombre de una categoría sea una carpeta HIJA segura.
/// GetInvalidFileNameChars ya prohíbe '\' y '/', pero no "." ni "..": una
/// categoría ".." apuntaría a la carpeta PADRE de Organizado (path traversal).
/// Windows además recorta el punto o espacio final ("Cocina." = "Cocina").
/// </summary>
public static class CategoryFolderName
{
    public static bool IsSafe(string? name) =>
        name is null
        || (name.Trim('.').Length > 0 && !name.EndsWith('.') && !name.EndsWith(' '));
}
