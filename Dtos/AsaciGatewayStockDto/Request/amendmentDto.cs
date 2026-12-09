
using Newtonsoft.Json.Linq;

namespace print_attestation.Dtos.AsaciGatewayStockDto.Request
{
    public class amendmentDto
    {

        // Informations qu'ont peut modifier sur une modification d'attestation du stock

        public string? driver_name { get; set; }
            public string? vehicle_model { get; set; }
            public string? vehicle_brand { get; set; }

            // Informations fiscales
            public string? taxpayer_number { get; set; }

            // Informations sur les primes
            public decimal? net_premium { get; set; }
            public decimal? total_premium { get; set; }
            public decimal? vat { get; set; }
        
    }
}
