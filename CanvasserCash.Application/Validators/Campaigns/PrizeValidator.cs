using CanvasserCash.Application.Dtos.Campaigns;
using FluentValidation;

namespace CanvasserCash.Application.Validators.Campaigns;

public class PrizeValidator : AbstractValidator<PrizeDto>
{
    public PrizeValidator()
    {
        RuleFor(x => x.CampaignId).GreaterThan(0).WithMessage("La campaña es obligatoria.");
        RuleFor(x => x.Name).NotEmpty().WithMessage("El nombre del premio es obligatorio.")
            .MaximumLength(150).WithMessage("El nombre no debe exceder 150 caracteres.");
        RuleFor(x => x.Description).MaximumLength(255).WithMessage("La descripción no debe exceder 255 caracteres.");
        RuleFor(x => x.Price).GreaterThan(0).WithMessage("El precio debe ser mayor a 0.");
        RuleFor(x => x.Stock).GreaterThanOrEqualTo(0).When(x => x.Stock.HasValue)
            .WithMessage("La cantidad disponible no puede ser negativa.");
    }
}
