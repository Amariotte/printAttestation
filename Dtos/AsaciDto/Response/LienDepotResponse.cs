using Newtonsoft.Json;
using System.Collections.Generic;

namespace print_attestation.Dtos.AsaciDto.Response
{


    public class LienDepotResponse
    {
        public string statut { get; set; }

        public string numero_demande { get; set; }

        public List<InformationAttestationAsaci> infos { get; set; }

        public AdditionalInformationAsaci additional_information { get; set; }

    }

    public class InformationAttestationAsaci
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

    public class AdditionalInformationAsaci
    {
        public string request_id { get; set; }

        public string status { get; set; }

        public string magic_link_expires_at { get; set; }

        public List<RequiredDocumentAsaci> required_documents { get; set; }
    }

    public class RequiredDocumentAsaci
    {
        public int? production_index { get; set; }

        public string type { get; set; }

        public List<string> faces { get; set; }

        public List<string> optional_faces { get; set; }

        public List<string> accepted_types { get; set; }

        public string registration_number { get; set; }
    }

}

