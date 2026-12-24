using Newtonsoft.Json;
using print_attestation.Dtos.AsaciDto.Response;
using print_attestation.Enum;

namespace print_attestation.Interface
{
  

    

    public interface ISuiviSouscriptionRepository
    {
        // Demandes non terminées + demandes clôturées
        // dont les attestations ne sont pas encore récupérées.



        Task InsertAttestationsRisques();

        Task<List<string>> GetDemandesARecupererAttestationAsync();
      

        Task<List<string>> GetDemandesADistribuerAttestationAsync();


        Task<int> ExpirerDemandesEnAttenteAsync(CancellationToken cancellationToken);
        Task<List<DemandeSuiviDto>> GetDemandesASuivreAsync();
        Task DistribuerLesAttestationsAsync(string requestId);





        Task MettreAJourEtapeAttestation(string requestId, ETAPE_ATTESTATIONS etapeAttestation, string listeAttestationsJson);
        // Mise à jour du statut et de la réponse PPGateway.
       
        
        
        Task MettreAJourStatutRequeteAsync(string requestId, string statut, string reponseJson);

        // Enregistrement de la réponse des attestations.




    }

}
