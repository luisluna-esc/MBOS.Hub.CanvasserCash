using CanvasserCash.Application.Dtos.Campaigns;
using FluentValidation;

namespace CanvasserCash.Application.Validators.Campaigns;

public class CanvasserValidator : AbstractValidator<CanvasserDto>
{
    public CanvasserValidator()
    {
        RuleFor(x => x.TeamId).GreaterThan(0).WithMessage("El equipo es obligatorio.");
        RuleFor(x => x.FullName).NotEmpty().WithMessage("El nombre del colportor es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no debe exceder 150 caracteres.");
        RuleFor(x => x.DocumentNumber).MaximumLength(30).WithMessage("El documento no debe exceder 30 caracteres.");
        RuleFor(x => x.Phone).MaximumLength(30).WithMessage("El teléfono no debe exceder 30 caracteres.");
    }
}
