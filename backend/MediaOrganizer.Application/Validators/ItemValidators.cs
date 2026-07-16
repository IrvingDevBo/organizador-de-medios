using FluentValidation;
using MediaOrganizer.Application.DTOs.Configuracion;
using MediaOrganizer.Application.DTOs.Items;
using MediaOrganizer.Application.DTOs.Links;

namespace MediaOrganizer.Application.Validators;

public class ClasificarRequestValidator : AbstractValidator<ClasificarRequest>
{
    public ClasificarRequestValidator()
    {
        RuleFor(x => x.CategoriaId)
            .GreaterThan(0).WithMessage("La categoría es obligatoria.");

        // Estrellas es opcional (PRD 6.2), pero si viene debe estar en 1..5
        RuleFor(x => x.Estrellas)
            .InclusiveBetween(1, 5).When(x => x.Estrellas.HasValue)
            .WithMessage("Las estrellas deben estar entre 1 y 5.");

        // v1.1: la descripción es opcional y con tope razonable
        RuleFor(x => x.Descripcion)
            .MaximumLength(2000).WithMessage("La descripción no puede superar los 2000 caracteres.");
    }
}

/// <summary>v1.1 — edición de descripción desde la biblioteca (RF-F06).</summary>
public class ActualizarDescripcionValidator : AbstractValidator<ActualizarDescripcionRequest>
{
    public ActualizarDescripcionValidator()
    {
        RuleFor(x => x.Descripcion)
            .MaximumLength(2000).WithMessage("La descripción no puede superar los 2000 caracteres.");
    }
}

public class EstrellasRequestValidator : AbstractValidator<EstrellasRequest>
{
    public EstrellasRequestValidator()
    {
        RuleFor(x => x.Estrellas)
            .InclusiveBetween(1, 5).When(x => x.Estrellas.HasValue)
            .WithMessage("Las estrellas deben estar entre 1 y 5.");
    }
}

public class IngresarLinksValidator : AbstractValidator<IngresarLinksRequest>
{
    public IngresarLinksValidator()
    {
        RuleFor(x => x.Texto)
            .NotEmpty().WithMessage("Debes pegar al menos una URL o el texto del chat.");
    }
}

public class GuardarConfiguracionValidator : AbstractValidator<GuardarConfiguracionRequest>
{
    public GuardarConfiguracionValidator()
    {
        RuleFor(x => x.RutaInbox)
            .NotEmpty().WithMessage("La ruta del inbox es obligatoria.");
        RuleFor(x => x.RutaOrganizado)
            .NotEmpty().WithMessage("La ruta de la carpeta organizada es obligatoria.")
            .Must((req, org) => !string.Equals(org?.TrimEnd('\\'), req.RutaInbox?.TrimEnd('\\'),
                StringComparison.OrdinalIgnoreCase))
            .WithMessage("El inbox y la carpeta organizada no pueden ser la misma ruta.");

        // v1.4: la carpeta "Para eliminar" es opcional; si viene, no puede
        // ser la misma que el inbox (el escaneo la excluiría entera).
        RuleFor(x => x.RutaParaEliminar)
            .Must((req, ruta) => string.IsNullOrWhiteSpace(ruta) ||
                !string.Equals(ruta.TrimEnd('\\'), req.RutaInbox?.TrimEnd('\\'),
                    StringComparison.OrdinalIgnoreCase))
            .WithMessage("La carpeta 'Para eliminar' no puede ser la misma que el inbox.");
    }
}
