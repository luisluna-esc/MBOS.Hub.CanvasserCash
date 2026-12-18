using CanvasserCash.Application.Dtos.Campaigns;
using FluentValidation;

namespace CanvasserCash.Application.Validators.Campaigns;

public class TeamValidator : AbstractValidator<TeamDto>
{
    public TeamValidator()
    {
        RuleFor(x => x.CampaignId).GreaterThan(0).WithMessage("La campaña es obligatoria.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("El nombre del equipo es obligatorio.")
            .MaximumLength(100).WithMessage("El nombre no debe exceder 100 caracteres.");
    }
}
