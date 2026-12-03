
using Newtonsoft.Json;
using System.Collections.Generic;

namespace print_attestation.Dtos.Souscriptions
{
    public class SouscriptionStatutResponse
    {
        [JsonProperty("statut")]
        public string Statut { get; set; }

        [JsonProperty("numero_demande")]
        public string NumeroDemande { get; set; }

        [JsonProperty("infos")]
        public List<InformationAttestation> Infos { get; set; }

        [JsonProperty("additional_information")]
        public AdditionalInformation AdditionalInformation { get; set; }
    }

    public class InformationAttestation
    {
        [JsonProperty("numero_attestation")]
        public string NumeroAttestation { get; set; }

        [JsonProperty("numero_immatriculation")]
        public string NumeroImmatriculation { get; set; }

        [JsonProperty("numero_chassis")]
        public string NumeroChassis { get; set; }

        [JsonProperty("date_effet")]
        public string DateEffet { get; set; }

        [JsonProperty("date_echeance")]
        public string DateEcheance { get; set; }

        [JsonProperty("lien_pdf")]
        public string LienPdf { get; set; }

        [JsonProperty("lien_image")]
        public string LienImage { get; set; }

        [JsonProperty("lien_qrcode")]
        public string LienQrcode { get; set; }
    }

    public class AdditionalInformation
    {
        [JsonProperty("request_id")]
        public string RequestId { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("magic_link_expires_at")]
        public string MagicLinkExpiresAt { get; set; }

        [JsonProperty("required_documents")]
        public List<RequiredDocument> RequiredDocuments { get; set; }
    }

    public class RequiredDocument
    {
        [JsonProperty("production_index")]
        public int? ProductionIndex { get; set; }

        [JsonProperty("type")]
        public string Type { get; set; }

        [JsonProperty("faces")]
        public List<string> Faces { get; set; }

        [JsonProperty("optional_faces")]
        public List<string> OptionalFaces { get; set; }

        [JsonProperty("accepted_types")]
        public List<string> AcceptedTypes { get; set; }

        [JsonProperty("registration_number")]
        public string RegistrationNumber { get; set; }
    }
}
