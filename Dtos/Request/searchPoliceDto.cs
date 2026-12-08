using FluentValidation;

namespace print_attestation.Dtos.Request
{
    public class searchPoliceDto
    {
        public string? numPolice { get; set; }
        public string? codeIntermediaire{ get; set; }
        public string? numAvenant { get; set; }
    }

    public class searchPoliceDtoValidator : AbstractValidator<searchPoliceDto>
    {
        public searchPoliceDtoValidator()
        {
            RuleFor(x => x.numPolice)
               .NotEmpty().WithMessage("Le numéro de la police est obligatoire.");

            RuleFor(x => x.codeIntermediaire)
                   .NotEmpty().WithMessage("Le code de l'intermédiaire est obligatoire.");
        }
    }
}
