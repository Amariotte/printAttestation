
using Newtonsoft.Json.Linq;

namespace print_attestation.Dtos.AsaciGatewayStockDto.Request
{
    public class insuredChangeDto
    {
        
            // Informations sur l'assuré
            public string? insured_name { get; set; }
            public string? insured_code { get; set; }
            public string? insured_phone { get; set; }
            public string? insured_email { get; set; }
            public string? insured_postal_code { get; set; }
            public string? insured_profession { get; set; }
            public DateTime? insured_birthdate { get; set; }
            public string? insured_city { get; set; }
            public string? insured_street { get; set; }

            // Informations sur le souscripteur / client
            public string? customer_name { get; set; }
            public string? customer_type { get; set; }
            public string? customer_phone { get; set; }
            public string? customer_email { get; set; }
            public string? customer_postal_code { get; set; }

            // Informations fiscales
            public string? taxpayer_number { get; set; }

            // Informations sur les primes
            public decimal? net_premium { get; set; }
            public decimal? total_premium { get; set; }
            public decimal? vat { get; set; }
        
    }
}
