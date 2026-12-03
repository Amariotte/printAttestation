using FluentValidation;

namespace print_attestation.Dtos.Request
{
    public class souscriptionDto
    {
        public string? numPolice { get; set; }
        public string? codeIntermediaire { get; set; }
        public int? numAvenant { get; set; }
    }

    public class souscriptionDtoValidator : AbstractValidator<souscriptionDto>
    {
        public souscriptionDtoValidator()
        {
            RuleFor(x => x.numPolice)
               .NotEmpty().WithMessage("Le numéro de police est obligatoire.");

            RuleFor(x => x.codeIntermediaire)
                .NotEmpty().WithMessage("Le code de l'intermédiaire est obligatoire.");

            RuleFor(x => x.numAvenant)
                .GreaterThan(0).WithMessage("Le numéro d'avenant doit être valide.");
        }
    }
}
