namespace print_attestation.Dtos.AsaciDto.Request
{
    using System.Text.Json.Serialization;

    public class SouscriptionRequest
    {
        public string code_demandeur { get; set; } = string.Empty;

        public string code_intermediaire { get; set; } = string.Empty;

        public string code_compagnie { get; set; } = string.Empty;
        public decimal taux_bns { get; set; } = 0;
        public decimal taux_accessoires_courtier { get; set; } = 0;

        public List<DemandeEditionRequest> liste_demande { get; set; } = new();
    }
}
