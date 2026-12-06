namespace print_attestation.Services
{

    using System;
    using System.Collections.Generic;
    using global::print_attestation.Dtos.AsaciDto.Response;
    using global::print_attestation.Enum;
    using Newtonsoft.Json;

    namespace print_attestation.Services
    {
        public class StatutSouscriptionService
        {
            private static readonly HashSet<string> StatutsFinaux =
                new(StringComparer.OrdinalIgnoreCase)
                {
                STATUT_SOUSCRIPTION.CLOTURE,
                STATUT_SOUSCRIPTION.EXPIRE,
                STATUT_SOUSCRIPTION.A_CORRIGER,
                STATUT_SOUSCRIPTION.ERREUR_TRANSMISSION
                };

            public bool EstStatutFinal(string statut)
            {
                return !string.IsNullOrWhiteSpace(statut)
                       && StatutsFinaux.Contains(statut);
            }

            public object ConstruireEvenement(
                string requestId,
                string statut, string statutJson)
            {

                string statutMessage = "";
                if (!(string.IsNullOrWhiteSpace(statutJson)))
                {
                    var jsonStatut = JsonConvert.DeserializeObject<StatutDemandeResponseDto>(statutJson);
                    statutMessage = jsonStatut.next_action.text;
                }

                var (message, action) = statut?.ToUpperInvariant() switch
                {
                    "EN_ATTENTE_DOCUMENTS" => (
                        "Votre demande a été créée. Les pièces justificatives sont attendues.",
                        "TRANSMETTRE_LIEN"
                    ),

                    "DOCUMENTS_RECUS" => (
                        "Vos pièces ont été reçues. Transmission à eLink en cours.",
                        "AUCUNE"
                    ),

                    "TRANSMIS_ELINK" => (
                        "Vos pièces sont en cours de contrôle par eLink.",
                        "AUCUNE"
                    ),

                    "A_CORRIGER" => (
                       statutMessage,
                        "TRANSMETTRE_NOUVEAU_LIEN"
                    ),

                    "VALIDE" => (
                        "Vos pièces ont été validées. Vous pouvez procéder au paiement.",
                        "OUVRIR_PAIEMENT"
                    ),

                    "CLOTURE" => (
                        "Votre prime a été réglée et vos attestations sont disponibles.",
                        "TELECHARGER_ATTESTATIONS"
                    ),

                    "EXPIRE" => (
                        "Le lien de soumission a expiré. Une nouvelle demande peut être nécessaire.",
                        "CREER_NOUVELLE_DEMANDE"
                    ),

                    "ERREUR_TRANSMISSION" => (
                        "Une erreur de transmission vers eLink est survenue. Veuillez contacter le support.",
                        "CONTACTER_SUPPORT"
                    ),

                    _ => (
                        "Le statut de votre demande a été mis à jour.",
                        "AUCUNE"
                    )
                };

                return new
                {
                    request_id = requestId,
                    statut = statut,
                    message = message,
                    action = action,
                    est_final = EstStatutFinal(statut),
                    date_verification = DateTime.UtcNow
                };
            }
        }
    }

}
