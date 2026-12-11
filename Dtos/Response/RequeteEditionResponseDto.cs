namespace print_attestation.Dtos.Response
{
    public class RequeteEditionResponseDto
    {
        public int id { get; set; }
        public string? codeIntermediaire { get; set; }
        public string? numAvenant { get; set; }
        public string? numPolice { get; set; }
        public string? numQuittance { get; set; }
        public string? idempotencyKey { get; set; }
        public string? requeteId { get; set; }
        public string? statutAsaci { get; set; }
        public string? lienPaiement { get; set; }
        public string? refPaiement { get; set; }
        public decimal? montantPaiement { get; set; }
        public DateTime? dateExpirationLienMagic { get; set; }
        public DateTime? dateEffet { get; set; }
        public DateTime? dateSouscription { get; set; }
        public DateTime? dateEcheance { get; set; }
        public string? lienMagic { get; set; }
        public bool? attestationsRecuperees { get; set; }
        public string? etapeAttestations { get; set; }
        public int userEditeurId { get; set; }
        public DateTime? createdAt { get; set; }
        public DateTime? updatedAt { get; set; }
    }
}
