using FluentValidation;

namespace print_attestation.Dtos.Request
{
    public class souscriptionDto
    {
        public string? numQuittance { get; set; }
        public int? userId { get; set; }
    }

    public class souscriptionDtoValidator : AbstractValidator<souscriptionDto>
    {
        public souscriptionDtoValidator()
        {
            RuleFor(x => x.numQuittance)
               .NotEmpty().WithMessage("Le numéro de la quittance est obligatoire.");

        
        }
    }
}
