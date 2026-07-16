using FluentValidation;
using MediaOrganizer.Application.DTOs.Settings;
using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.DTOs.Links;

namespace MediaOrganizer.Application.Validators;

public class ClassifyRequestValidator : AbstractValidator<ClassifyRequest>
{
    public ClassifyRequestValidator()
    {
        RuleFor(x => x.CategoryId)
            .GreaterThan(0).WithMessage("La categoría es obligatoria.");

        // Stars es opcional (PRD 6.2), pero si viene debe estar en 1..5
        RuleFor(x => x.Stars)
            .InclusiveBetween(1, 5).When(x => x.Stars.HasValue)
            .WithMessage("Las estrellas deben estar entre 1 y 5.");

        // v1.1: la descripción es opcional y con tope razonable
        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("La descripción no puede superar los 2000 caracteres.");
    }
}

/// <summary>v1.1 — edición de descripción desde la biblioteca (RF-F06).</summary>
public class ActualizarDescriptionValidator : AbstractValidator<UpdateDescriptionRequest>
{
    public ActualizarDescriptionValidator()
    {
        RuleFor(x => x.Description)
            .MaximumLength(2000).WithMessage("La descripción no puede superar los 2000 caracteres.");
    }
}

public class StarsRequestValidator : AbstractValidator<StarsRequest>
{
    public StarsRequestValidator()
    {
        RuleFor(x => x.Stars)
            .InclusiveBetween(1, 5).When(x => x.Stars.HasValue)
            .WithMessage("Las estrellas deben estar entre 1 y 5.");
    }
}

public class AddLinksValidator : AbstractValidator<AddLinksRequest>
{
    public AddLinksValidator()
    {
        RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Debes pegar al menos una URL o el texto del chat.");
    }
}

public class SaveSettingsValidator : AbstractValidator<SaveSettingsRequest>
{
    public SaveSettingsValidator()
    {
        RuleFor(x => x.InboxPath)
            .NotEmpty().WithMessage("La ruta del inbox es obligatoria.");
        RuleFor(x => x.OrganizedPath)
            .NotEmpty().WithMessage("La ruta de la carpeta organizada es obligatoria.")
            .Must((req, org) => !string.Equals(org?.TrimEnd('\\'), req.InboxPath?.TrimEnd('\\'),
                StringComparison.OrdinalIgnoreCase))
            .WithMessage("El inbox y la carpeta organizada no pueden ser la misma ruta.");

        // v1.4: la carpeta "Para eliminar" es opcional; si viene, no puede
        // ser la misma que el inbox (el escaneo la excluiría entera).
        RuleFor(x => x.ToDeletePath)
            .Must((req, ruta) => string.IsNullOrWhiteSpace(ruta) ||
                !string.Equals(ruta.TrimEnd('\\'), req.InboxPath?.TrimEnd('\\'),
                    StringComparison.OrdinalIgnoreCase))
            .WithMessage("La carpeta 'Para eliminar' no puede ser la misma que el inbox.");
    }
}
