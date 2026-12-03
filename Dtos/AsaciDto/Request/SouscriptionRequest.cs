namespace print_attestation.Dtos.AsaciDto.Request
{
    using System.Text.Json.Serialization;

    public class SouscriptionRequest
    {
        [JsonPropertyName("code_demandeur")]
        public string CodeDemandeur { get; set; } = string.Empty;

        [JsonPropertyName("code_intermediaire")]
        public string CodeIntermediaire { get; set; } = string.Empty;

        [JsonPropertyName("code_compagnie")]
        public string CodeCompagnie { get; set; } = string.Empty;

        [JsonPropertyName("liste_demande")]
        public List<DemandeEditionRequest> ListeDemande { get; set; } = new();
    }
}
