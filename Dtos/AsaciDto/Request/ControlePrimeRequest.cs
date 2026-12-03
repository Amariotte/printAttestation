using Newtonsoft.Json;

namespace print_attestation.Dtos.AsaciDto.Request
{
   
        public class ControlePrimeRequest
        {
            [JsonProperty("formule")]
            public string Formule { get; set; }
        }
    
}
