using CanvasserCash.Application.Dtos.Campaigns;
using FluentValidation;

namespace CanvasserCash.Application.Validators.Campaigns;

public class DailyReportValidator : AbstractValidator<DailyReportDto>
{
    public DailyReportValidator()
    {
        RuleFor(x => x.CanvasserId).GreaterThan(0).WithMessage("El colportor es obligatorio.");
        RuleFor(x => x.ReportDate).NotEmpty().WithMessage("La fecha es obligatoria.");
        RuleFor(x => x.Hours).InclusiveBetween(0, 24).WithMessage("Las horas deben estar entre 0 y 24.");
        RuleFor(x => x.Presentations).GreaterThanOrEqualTo(0).WithMessage("Las presentaciones no pueden ser negativas.");
        RuleFor(x => x.Books).GreaterThanOrEqualTo(0).WithMessage("Los libros no pueden ser negativos.");
        RuleFor(x => x).Must(x => x.Hours > 0 || x.Presentations > 0 || x.Books > 0)
            .WithMessage("Registre al menos horas, presentaciones o libros.");
        RuleFor(x => x.Notes).MaximumLength(255).WithMessage("La observación no debe exceder 255 caracteres.");
    }
}
