namespace print_attestation.Dtos.AsaciDto.Response
{

    using System;
    using System.Collections.Generic;
    using global::print_attestation.Dtos.Souscriptions;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    namespace print_attestation.Dtos.Souscriptions
    {
        public class SuiviDemandeResponse
        {
            public string request_id { get; set; }

            public string status { get; set; }

            public string organization_code { get; set; }

            public string office_code { get; set; }

            public string certificate_type { get; set; }

            public List<RequiredDocumentResponse> required_documents { get; set; }

            public List<DocumentRecuResponse> received_documents { get; set; }

            public List<HistoriqueStatutResponse> history { get; set; }

            public ELinkResponse elink { get; set; }
        }

        // Documents attendus







        // Documents effectivement reçus
        public class DocumentRecuResponse
        {
            public int submission_version { get; set; }
            public int? production_index { get; set; }

            public string type { get; set; }

            public string face { get; set; }

            public string mime_type { get; set; }

            public long size { get; set; }

            public string sha256 { get; set; }
        }

        // Historique des changements de statut
        public class HistoriqueStatutResponse
        {
            public string from { get; set; }

            public string to { get; set; }

            public string cause { get; set; }

            public DateTimeOffset at { get; set; }
        }

        // Informations de transmission eLink
        public class ELinkResponse
        {
            public int version { get; set; }

            public string status { get; set; }

            public DateTimeOffset? sent_at { get; set; }

            public JObject response { get; set; }
        }
    }

}
