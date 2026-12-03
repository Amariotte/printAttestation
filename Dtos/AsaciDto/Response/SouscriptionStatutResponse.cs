
using Newtonsoft.Json;
using System.Collections.Generic;

namespace print_attestation.Dtos.Souscriptions
{
    public class SouscriptionStatutResponse
    {
        public string statut { get; set; }

        public string numero_demande { get; set; }

        public List<InformationAttestation> infos { get; set; }

        public AdditionalInformation additional_information { get; set; }
    }

    public class InformationAttestation
    {
        public string numero_attestation { get; set; }

        public string numero_immatriculation { get; set; }

        public string numero_chassis { get; set; }

        public string date_effet { get; set; }

        public string date_echeance { get; set; }

        public string lien_pdf { get; set; }

        public string lien_image { get; set; }

        public string lien_qrcode { get; set; }
    }

    public class AdditionalInformation
    {
        public string request_id { get; set; }

        public string status { get; set; }

        public string magic_link_expires_at { get; set; }

        public List<RequiredDocumentResponse> required_documents { get; set; }
    }


}
