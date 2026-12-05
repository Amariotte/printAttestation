
namespace print_attestation.Dtos.Response
{
    public class PoliceResponseDto
    {
        public string? numPolice { get; set; }
        public string? numAvenant { get; set; }
        public string? codeIntermediaire { get; set; }
        public string? nomIntermediaire { get; set; }
        public DateTime? dateEffet { get; set; }
        public DateTime? dateEcheance { get; set; }
        public DateTime? dateCreation { get; set; }
        public string? numQuittance{ get; set; }
        public decimal? primeNette{ get; set; }
        public decimal? primeTotale{ get; set; }
        public string? nomAssure { get; set; }
    }
}
