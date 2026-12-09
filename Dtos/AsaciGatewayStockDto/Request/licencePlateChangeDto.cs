
using Newtonsoft.Json.Linq;

namespace print_attestation.Dtos.AsaciGatewayStockDto.Request
{
    public class licencePlateChangeDto
    {

        // Informations qu'ont peut modifier sur une modification d'attestation du stock

            public string? licence_plate { get; set; }

            // Informations fiscales
            public string? taxpayer_number { get; set; }

            // Informations sur les primes
            public decimal? net_premium { get; set; }
            public decimal? total_premium { get; set; }
            public decimal? vat { get; set; }
        
    }
}
