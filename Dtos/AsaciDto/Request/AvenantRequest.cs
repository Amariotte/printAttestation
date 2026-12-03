
using Newtonsoft.Json.Linq;

namespace print_attestation.Dtos.AsaciDto.Request
{
    public class AvenantRequest
    {
        // À compléter selon le schéma officiel PPGateway.
        // Exemple : numéro de police, type d'avenant,
        // date d'effet et données à modifier.

        public JObject Donnees { get; set; }
    }
}
