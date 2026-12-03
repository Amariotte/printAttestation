

namespace print_attestation.Dtos.Souscriptions
{

    public class RequiredDocumentResponse
    {
        public int? production_index { get; set; }

        public string type { get; set; }

        public List<string> faces { get; set; }

        public List<string> optional_faces { get; set; }

        public List<string> accepted_types { get; set; }

        public string? immatriculation { get; set; }
        public string? registration_number { get; set; }
    }



}
