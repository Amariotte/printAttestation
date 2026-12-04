namespace print_attestation.Dtos.AsaciDto.Response
{
    public class SuiviSouscriptionResponse
    {
        public string? request_id { get; set; }
        public string? status { get; set; }
        public string? organization_code { get; set; }
        public string? office_code { get; set; }
        public string? certificate_type { get; set; }

        public List<DocumentRequis>? required_documents { get; set; }

        public List<DocumentRecu>? received_documents { get; set; }

        public List<HistoriqueSouscription>? history { get; set; }

        public ELinkInfo? elink { get; set; }
    }

    public class DocumentRequis
    {
        public int? production_index { get; set; }
        public string? type { get; set; }

        public List<string>? faces { get; set; }

        public List<string>? optional_faces { get; set; }

        public string? immatriculation { get; set; }

        public List<string>? accepted_types { get; set; }
    }













    public class DocumentRecu
    {
        public int? submission_version { get; set; }
        public int? production_index { get; set; }

        public string? type { get; set; }
        public string? face { get; set; }

        public string? mime_type { get; set; }

        public long? size { get; set; }

        public string? sha256 { get; set; }
    }


    public class HistoriqueSouscription
    {
        public string? from { get; set; }
        public string? to { get; set; }
        public string? cause { get; set; }

        public DateTime? at { get; set; }
    }

    public class ELinkInfo
    {
        public int? version { get; set; }
        public string? status { get; set; }
        public DateTime? sent_at { get; set; }

        public Dictionary<string, object>? response { get; set; }
    }
}
