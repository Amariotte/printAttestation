
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Org.BouncyCastle.Ocsp;
using print_attestation.ContextDb;
using print_attestation.Dtos.AsaciDto.Response;
using print_attestation.Enum;
using print_attestation.Interface;

public class SuiviSouscriptionRepository : ISuiviSouscriptionRepository
{
    protected readonly askContext _context;
    private readonly ILogger<SuiviSouscriptionRepository> _logger;

    public SuiviSouscriptionRepository( askContext context, ILogger<SuiviSouscriptionRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Récupère les demandes dont le traitement n'est pas terminé.
    /// Les demandes CLOTURE doivent également être récupérées
    /// tant que leurs attestations ne sont pas enregistrées.
    /// </summary>
    public async Task<List<string>> GetDemandesARecupererAttestationAsync()
    {
        return await _context.t_requete_edition
            .AsNoTracking()
            .Where(x =>
                !string.IsNullOrEmpty(x.r_requete_id) &&
                x.r_statut_asaci == STATUT_SOUSCRIPTION.CLOTURE.ToString() &&
                (x.r_attestations_recuperees == false ||
                 x.r_attestations_recuperees == null)
            )
            .Select(x => x.r_requete_id!)
            .ToListAsync();
    }

    /// <summary>
    /// Met à jour le statut de la demande.
    /// </summary>
    public async Task MettreAJourStatutAsync( string requestId, string statut,string reponseJson)
    {
        var demande = await _context.t_requete_edition.FirstOrDefaultAsync(x => x.r_requete_id == requestId);

        if (demande == null)
        {
            _logger.LogWarning("Demande introuvable : {RequestId}", requestId);
            return;
        }


        var jsonStatut = JsonConvert.DeserializeObject<StatutDemandeResponseDto>(reponseJson);

        if (jsonStatut.next_action?.tone == "bad")
        {
            statut = STATUT_SOUSCRIPTION.A_CORRIGER.ToString();
        }


        demande.r_statut_asaci = statut;
        demande.r_response_statut_json = reponseJson;

  
        await _context.SaveChangesAsync();
    }

    public async Task EnregistrerAttestationsAsync(string requestId, List<CertificateInfo> certificates)
    {
        var demande = await _context.t_requete_edition.FirstOrDefaultAsync(x => x.r_requete_id == requestId);

        if (demande == null)
        {
            _logger.LogWarning( "Demande introuvable pour les attestations : {RequestId}",requestId);
            return;
        }

        foreach (var certificate in certificates)
        {
            var d = await _context.t_requete_edition_ligne
         .FirstOrDefaultAsync(r => r.r_id_requete_edition_fk == demande.r_id && r.r_numero_immatriculation == certificate.licence_plate);

            if (!(d == null))
            {
                d.r_lien_attestation = certificate.download_link;
                _context.t_requete_edition_ligne.Update(d);

            }

        }

        demande.r_attestations_recuperees = true;
        _context.t_requete_edition.Update(demande);


        await _context.SaveChangesAsync();

        _logger.LogInformation("Attestations enregistrées pour {RequestId}", requestId);
    }




    public async Task<List<DemandeSuiviDto>> GetDemandesASuivreAsync()
    {

        var statutsASuivre = new[]
       {
            STATUT_SOUSCRIPTION.EN_ATTENTE_DOCUMENTS,
            STATUT_SOUSCRIPTION.DOCUMENTS_RECUS,
            STATUT_SOUSCRIPTION.TRANSMIS_ELINK,
            STATUT_SOUSCRIPTION.A_CORRIGER,
            STATUT_SOUSCRIPTION.VALIDE,
        };



        var demandes = await _context.t_requete_edition
            .AsNoTracking()
            .Where(x =>
                x.r_requete_id != null &&
                x.r_requete_id != "" &&
                (
                    x.r_statut_asaci == null ||
                    x.r_statut_asaci == "" ||
                    statutsASuivre.Contains(x.r_statut_asaci)
                )
            )
            .Select(x => new DemandeSuiviDto
            {
                requestId = x.r_requete_id,
                statutActuel = x.r_statut_asaci
            })
            .ToListAsync();

        return demandes;
    }




}
