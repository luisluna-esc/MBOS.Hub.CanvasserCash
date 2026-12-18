using CanvasserCash.Application.Dtos.Campaigns;
using FluentValidation;

namespace CanvasserCash.Application.Validators.Campaigns;

public class CampaignValidator : AbstractValidator<CampaignDto>
{
    public CampaignValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("El nombre de la campaña es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no debe exceder 150 caracteres.");
        RuleFor(x => x.StartDate).NotEmpty().WithMessage("La fecha de inicio es obligatoria.");
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate).When(x => x.EndDate.HasValue)
            .WithMessage("La fecha de fin no puede ser anterior a la de inicio.");
        RuleFor(x => x.HourValue).GreaterThanOrEqualTo(0).WithMessage("El valor por hora no puede ser negativo.");
        RuleFor(x => x.PresentationValue).GreaterThanOrEqualTo(0).WithMessage("El valor por presentación no puede ser negativo.");
        RuleFor(x => x.BookValue).GreaterThanOrEqualTo(0).WithMessage("El valor por libro no puede ser negativo.");
        RuleFor(x => x.BonusValue).GreaterThanOrEqualTo(0).WithMessage("El valor del bono no puede ser negativo.");
        RuleFor(x => x.BonusGoal).MaximumLength(255).WithMessage("La meta del bono no debe exceder 255 caracteres.");
    }
}
