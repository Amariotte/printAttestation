using Newtonsoft.Json;

namespace print_attestation.Dtos.AsaciDto.Response
{
  
public class PaymentLinkResponse
    {
        public string request_id { get; set; }

        public string payment_link { get; set; }

        public string payment_reference { get; set; }

        public decimal amount { get; set; }

        public string next_step { get; set; }
    }





}
