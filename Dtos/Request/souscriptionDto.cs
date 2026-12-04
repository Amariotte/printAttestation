using FluentValidation;

namespace print_attestation.Dtos.Request
{
    public class souscriptionDto
    {
        public string? numPolice { get; set; }
        public string? codeIntermediaire { get; set; }
        public string? numAvenant { get; set; }
        public int? userId { get; set; }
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
                .NotEmpty().WithMessage("Le numéro d'avenant est obligatoire.");
        }
    }
}
