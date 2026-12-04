namespace print_attestation.Dtos.AsaciDto.Response
{
    public class VerificationAttestationResponse
    {
        public string? request_id { get; set; }

        public bool available { get; set; }

        public int certificate_count { get; set; }

        public List<CertificateInfo>? certificates { get; set; }

        public List<DeliveryInfo>? deliveries { get; set; }

    }

    public class CertificateInfo
    {
        public string? production_reference { get; set; }

        public string? reference { get; set; }

        public string? certificate_type { get; set; }

        public string? certificate_variant { get; set; }

        public string? licence_plate { get; set; }

        public string? vehicle_chassis { get; set; }

        public string? download_link { get; set; }
    }

    public class DeliveryInfo
    {
        public string? @event { get; set; }

        public string? reference { get; set; }

        public string? download_link { get; set; }

        public DateTime? created_at { get; set; }

        public List<CertificateInfo>? certificates { get; set; }
    }
}
