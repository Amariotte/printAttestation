using print_attestation.Dtos.AsaciDto.Response;

namespace print_attestation.Interface
{
  

    

    public interface ISuiviSouscriptionRepository
    {
        // Demandes non terminées + demandes clôturées
        // dont les attestations ne sont pas encore récupérées.
        Task<List<DemandeSuiviDto>> GetDemandesASuivreAsync();
        Task<List<string>> GetDemandesARecupererAttestationAsync();

        Task GetRequeteEditionLigneASuivreAsync();
        // Mise à jour du statut et de la réponse PPGateway.
        Task MettreAJourStatutAsync( string requestId,string statut,string reponseJson);

        // Enregistrement de la réponse des attestations.
        Task EnregistrerAttestationsAsync( string requestId, List<CertificateInfo> certificates);





    }

}
