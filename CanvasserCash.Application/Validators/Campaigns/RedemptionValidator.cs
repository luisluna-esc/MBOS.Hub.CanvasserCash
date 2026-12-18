using CanvasserCash.Application.Dtos.Campaigns;
using FluentValidation;

namespace CanvasserCash.Application.Validators.Campaigns;

public class RedemptionValidator : AbstractValidator<RedemptionDto>
{
    public RedemptionValidator()
    {
        RuleFor(x => x.CanvasserId).GreaterThan(0).WithMessage("El colportor es obligatorio.");
        RuleFor(x => x.PrizeId).GreaterThan(0).WithMessage("El premio es obligatorio.");
        RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("La cantidad debe ser mayor a 0.");
        RuleFor(x => x.RedemptionDate).NotEmpty().WithMessage("La fecha es obligatoria.");
        RuleFor(x => x.Notes).MaximumLength(255).WithMessage("La observación no debe exceder 255 caracteres.");
    }
}
