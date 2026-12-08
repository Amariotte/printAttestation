
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using OracleApi.Services;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.Tls;
using print_attestation.ContextDb;
using print_attestation.Dtos.AsaciDto.Response;
using print_attestation.Enum;
using print_attestation.Interface;

public class SuiviSouscriptionRepository : ISuiviSouscriptionRepository
{
    protected readonly askContext _context;
    private readonly ILogger<SuiviSouscriptionRepository> _logger;
    private readonly IOracleService _oracleService;

    public SuiviSouscriptionRepository(askContext context, ILogger<SuiviSouscriptionRepository> logger, IOracleService oracleService)
    {
        _context = context;
        _logger = logger;
        _oracleService = oracleService;
    }

    /// <summary>
    /// Récupère les demandes dont le traitement n'est pas terminé.
    /// Les demandes CLOTURE doivent également être récupérées
    /// tant que leurs attestations ne sont pas enregistrées.
    /// </summary>


    /// <summary>
    /// Met à jour le statut de la demande.
    /// </summary>
    public async Task MettreAJourStatutAsync(string requestId, string statut, string reponseJson)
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
        _context.t_requete_edition.Update(demande);

        await _context.SaveChangesAsync();
    }

    public async Task EnregistrerAttestationsAsync(string requestId, List<CertificateInfo> certificates)
    {
        var demande = await _context.t_requete_edition.FirstOrDefaultAsync(x => x.r_requete_id == requestId);

        if (demande == null)
        {
            _logger.LogWarning("Demande introuvable pour les attestations : {RequestId}", requestId);
            return;
        }

        foreach (var certificate in certificates)
        {
            var d = await _context.t_requete_edition_ligne
         .FirstOrDefaultAsync(r => r.r_id_requete_edition_fk == demande.r_id && r.r_numero_immatriculation == certificate.licence_plate);

            if (!(d == null))
            {
                d.r_lien_attestation = certificate.download_link;
                d.r_num_attestation = certificate.reference;
                d.r_atd_en_attente_synchro = true;
                _context.t_requete_edition_ligne.Update(d);

                // Insérer dans Oracle ATTESTATION_RISQUE après mise à jour du lien
                try
                {

                    var insertQuery = @"
                        INSERT INTO ORASSADM.ATTESTATION_RISQUE
                        (
                            CODEINTE, NUMEPOLI, NUMEAVEN, CODERISQ, DATEFFAT, DATECHAT,
                            INTATTLO, NATURISQ, CODTYPDO, CODEBRAN, CATERISQ, CODVILAT, CODGENAU,
                            MARQVEHI, TYPEVEHI, NUMEIMMA, NUMECHAS, PUISVEHI, CODEASSU, PROPATTE, ADREATTE,
                            CODEPROF, NATUDOCU, CREE_PAR, CREE__LE, IMPRATTE,
                            ATT_A_IM, IDENPARA, NATUATTE, MARQREMO, TYPEREMO,
                            NUMATTRE, CHASREMO, LIBERISQ, SEXERISQ, DATENAIS, CODTYPPE, NUMEPERM, DATDELPE,
                            LIEUPERM, TYPEMOTE, NUMEMOTE, POIDVEHI, CYLIVEHI, NOMBPLAC, DATEENTR,
                            ADRERISQ, CODEVILL, MATIINFL, FLGATTPR,
                            CODUSAAU, CODCATDO, CODE_EDI, CODINTGE, DATESOUS, IDENATTE, NUMEBORD, CODEZONE,
                            DATE_MEC, VALEVENA, VALENEUF, LIBPROAT, GENASSAT, MAILATTE, TELEATTE, COCASOPR,
                            CODZONTR, BOIPOSAT, NOM_UTIL, STATDEMA, NUMATTDI, LIEN_PDF, LIEN_IMG, LIEN__QR,
                            CODEOPER, REGICOMM, MATRREMO, ANNEREMO, CHAUTIRE
                        )
                        VALUES
                        (
                            :CODEINTE, :NUMEPOLI, :NUMEAVEN, :CODERISQ, :DATEFFAT, :DATECHAT,
                            :INTATTLO, :NATURISQ, :CODTYPDO, :CODEBRAN, :CATERISQ, :CODVILAT, :CODGENAU,
                            :MARQVEHI, :TYPEVEHI, :NUMEIMMA, :NUMECHAS, :PUISVEHI, :CODEASSU, :PROPATTE, :ADREATTE,
                            :CODEPROF, :NATUDOCU, :CREE_PAR, :CREE__LE, :IMPRATTE,
                            :ATT_A_IM, :IDENPARA, :NATUATTE, :MARQREMO, :TYPEREMO,
                            :NUMATTRE, :CHASREMO, :LIBERISQ, :SEXERISQ, :DATENAIS, :CODTYPPE, :NUMEPERM, :DATDELPE,
                            :LIEUPERM, :TYPEMOTE, :NUMEMOTE, :POIDVEHI, :CYLIVEHI, :NOMBPLAC, :DATEENTR,
                            :ADRERISQ, :CODEVILL, :MATIINFL, :FLGATTPR,
                            :CODUSAAU, :CODCATDO, :CODE_EDI, :CODINTGE, :DATESOUS, :IDENATTE, :NUMEBORD, :CODEZONE,
                            :DATE_MEC, :VALEVENA, :VALENEUF, :LIBPROAT, :GENASSAT, :MAILATTE, :TELEATTE, :COCASOPR,
                            :CODZONTR, :BOIPOSAT, :NOM_UTIL, :STATDEMA, :NUMATTDI, :LIEN_PDF, :LIEN_IMG, :LIEN__QR,
                            :CODEOPER, :REGICOMM, :MATRREMO, :ANNEREMO, :CHAUTIRE
                        )";



                    var now = DateTime.Now;
                    var numepoli = !string.IsNullOrEmpty(demande.r_num_police) ? (object)long.Parse(demande.r_num_police) : DBNull.Value;
                    var numeaven = !string.IsNullOrEmpty(demande.r_num_avenant) ? (object)long.Parse(demande.r_num_avenant) : 0;

                    var parameters = new Dictionary<string, object>
                    {
                          // Gestion de l'impression
                        { "IMPRATTE", "G" },
                        { "ATT_A_IM", "O" },
                         { "NATUATTE", "V" },
                        { "CODTYPDO", "AD" },
                         { "CODCATDO", "AD"},

                        { "CODEBRAN", 40 },
                          { "STATDEMA", "0" },
                        { "CODEOPER", "E" },
                         { "CODE_EDI", 100 },
                                                 { "MATIINFL", "N" },
                                                 { "FLGATTPR", "N" },

                        // Colonnes obligatoires
                        { "CODEINTE",  demande.r_code_intermediaire},
                        { "INTATTLO",  demande.r_code_intermediaire},
                        { "INTATTLO",  demande.r_code_intermediaire},
                        { "NUMEPOLI", numepoli },
                        { "NUMEAVEN", numeaven },
                        { "CODERISQ", d.r_code_risque},

                        // Identification de l'attestation
                     //   { "IDENATTE", d.r_id },
                       { "NUMATTDI", $"{certificate.licence_plate}_{d.r_id}" },

                        // Dates
                        { "DATEFFAT", demande.r_date_effet },
                        { "DATECHAT", demande.r_date_echeance },
                        { "DATESOUS", demande.r_date_souscription },
                        { "CREE__LE", now },

                      
                        // Nature et codes
                        { "NATURISQ", d.r_nature_risque },
                        { "NATUDOCU", d.r_nature_document},
                        { "CODGENAU", d.r_code_genre_auto },

                        // Branche et catégories
                        { "CATERISQ", d.r_cat_risque },
                        { "CODVILAT", d.r_code_ville_at},
                        { "IDENPARA", d.r_IDENPARA },

                        // Véhicule
                        { "MARQVEHI", d.r_marque_vehi },
                        { "TYPEVEHI", d.r_type_vehi },
                        { "NUMEIMMA", certificate.licence_plate ?? (object)DBNull.Value },
                        { "NUMECHAS", d.r_num_chassi  },
                        { "PUISVEHI", d.r_puis_vehi  },
                        { "POIDVEHI", d.r_poids_vehi },
                        { "CYLIVEHI", d.r_cylindre },
                        { "NOMBPLAC", d.r_nbre_place },
                        { "DATEENTR", d.r_date_entr },

                        // Remorque
                        { "MARQREMO", d.r_marque_remorque },
                        { "TYPEREMO", d.r_type_remorque },
                        { "CHASREMO", d.r_chassi_remorque },
                        { "MATRREMO", d.r_mat_remorque  },
                        { "ANNEREMO", d.r_annee_remorque },
                        { "CHAUTIRE", d.r_chautire },

                        // Assuré
                        { "CODEASSU", d.r_code_assure },
                        { "PROPATTE", d.r_nom_assure },
                        { "ADREATTE", d.r_adresse_assure },
                        { "CODEPROF", d.r_code_profession },

                        // Risque
                        { "ADRERISQ", d.r_adresse_assure  },
                        { "CODEVILL", d.r_code_ville},
                        { "LIBERISQ", d.r_lib_assure },
                        { "SEXERISQ", d.r_sexe_assure },
                        { "DATENAIS", d.r_date_naiss_assure},

                        // Permis de conduire
                        { "CODTYPPE",  d.r_type_permis },
                        { "NUMEPERM", d.r_num_permis },
                        { "DATDELPE", d.r_date_del_permis },
                        { "LIEUPERM", d.r_lieu_permis },

                        // Moteur
                        { "TYPEMOTE", d.r_type_moteur },
                        { "NUMEMOTE", d.r_num_moteur },

                        // Valeurs
                        { "VALEVENA", d.r_valeur_venale },
                        { "VALENEUF", d.r_valeur_neuf },


                        // Contacts
                        { "MAILATTE", d.r_mail_assure },
                        { "TELEATTE", d.r_tel_assure },
                        { "GENASSAT", d.r_genre_assure },

                        // Statut et opérateur
                      
                        { "CODUSAAU", d.r_code_usage },

                        // Codes additionnels
                        { "CODINTGE", demande.r_code_intermediaire },
                        { "CODEZONE", d.r_code_zone },
                        { "CODZONTR", d.r_code_zone_tp },
                        { "COCASOPR", d.r_code_cat_sp },

                        // Dates supplémentaires
                        { "DATE_MEC", d.r_date_mec },

                        // Bordereaux
                        { "NUMEBORD", d.r_LIBPROAT },

                        // Libellés
                        { "LIBPROAT", d.r_LIBPROAT },
                        { "BOIPOSAT", d.r_boite_postale },
                        { "NUMATTRE", d.r_NUMATTRE },

                        // Utilisateur et modification
                        { "CREE_PAR", "APPLICATION" },
                        { "NOM_UTIL", "APPLICATION" },

                        // Liens de ressources
                        { "LIEN_PDF", certificate.download_link ?? (object)DBNull.Value },
                        { "LIEN_IMG", certificate.download_link ?? (object)DBNull.Value },
                        { "LIEN__QR", certificate.download_link ?? (object)DBNull.Value  },

                        // Code QR
                        { "REGICOMM", d.r_rccm},

                    };

                    int rowsAffected = 0;
                    //   int rowsAffected = await _oracleService.ExecuteNonQueryAsync(insertQuery, parameters);
                    _logger.LogInformation("Attestation insérée dans Oracle : {LicencePlate}. Lignes affectées: {Count}", certificate.licence_plate, rowsAffected);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de l'insertion de l'attestation dans Oracle pour {LicencePlate}", certificate.licence_plate);
                    // Continuer le traitement même si l'insertion Oracle échoue

                }
            }

        }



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


    public async Task GetRequeteEditionLigneASuivreAsync()
    {


        var rqLines = await _context.t_requete_edition_ligne
            .AsNoTracking()
            .Include(x => x.r_requete_edition)
            .Where(x => x.r_atd_en_attente_synchro != true)
            .ToListAsync();


        foreach (var d in rqLines)
        {



            // Insérer dans Oracle ATTESTATION_RISQUE après mise à jour du lien
            try
            {

                var insertQuery = @"
                        INSERT INTO ORASSADM.ATTESTATION_RISQUE
                        (
                            CODEINTE, NUMEPOLI, NUMEAVEN, CODERISQ, DATEFFAT, DATECHAT,
                            INTATTLO, NATURISQ, CODTYPDO, CODEBRAN, CATERISQ, CODVILAT, CODGENAU,
                            MARQVEHI, TYPEVEHI, NUMEIMMA, NUMECHAS, PUISVEHI, CODEASSU, PROPATTE, ADREATTE,
                            CODEPROF, NATUDOCU, CREE_PAR, CREE__LE, IMPRATTE,
                            ATT_A_IM, IDENPARA, NATUATTE, MARQREMO, TYPEREMO,
                            NUMATTRE, CHASREMO, LIBERISQ, SEXERISQ, DATENAIS, CODTYPPE, NUMEPERM, DATDELPE,
                            LIEUPERM, TYPEMOTE, NUMEMOTE, POIDVEHI, CYLIVEHI, NOMBPLAC, DATEENTR,
                            ADRERISQ, CODEVILL, MATIINFL, FLGATTPR,
                            CODUSAAU, CODCATDO, CODE_EDI, CODINTGE, DATESOUS, IDENATTE, NUMEBORD, CODEZONE,
                            DATE_MEC, VALEVENA, VALENEUF, LIBPROAT, GENASSAT, MAILATTE, TELEATTE, COCASOPR,
                            CODZONTR, BOIPOSAT, NOM_UTIL, STATDEMA, NUMATTDI, LIEN_PDF, LIEN_IMG, LIEN__QR,
                            CODEOPER, REGICOMM, MATRREMO, ANNEREMO, CHAUTIRE
                        )
                        VALUES
                        (
                            :CODEINTE, :NUMEPOLI, :NUMEAVEN, :CODERISQ, :DATEFFAT, :DATECHAT,
                            :INTATTLO, :NATURISQ, :CODTYPDO, :CODEBRAN, :CATERISQ, :CODVILAT, :CODGENAU,
                            :MARQVEHI, :TYPEVEHI, :NUMEIMMA, :NUMECHAS, :PUISVEHI, :CODEASSU, :PROPATTE, :ADREATTE,
                            :CODEPROF, :NATUDOCU, :CREE_PAR, :CREE__LE, :IMPRATTE,
                            :ATT_A_IM, :IDENPARA, :NATUATTE, :MARQREMO, :TYPEREMO,
                            :NUMATTRE, :CHASREMO, :LIBERISQ, :SEXERISQ, :DATENAIS, :CODTYPPE, :NUMEPERM, :DATDELPE,
                            :LIEUPERM, :TYPEMOTE, :NUMEMOTE, :POIDVEHI, :CYLIVEHI, :NOMBPLAC, :DATEENTR,
                            :ADRERISQ, :CODEVILL, :MATIINFL, :FLGATTPR,
                            :CODUSAAU, :CODCATDO, :CODE_EDI, :CODINTGE, :DATESOUS, :IDENATTE, :NUMEBORD, :CODEZONE,
                            :DATE_MEC, :VALEVENA, :VALENEUF, :LIBPROAT, :GENASSAT, :MAILATTE, :TELEATTE, :COCASOPR,
                            :CODZONTR, :BOIPOSAT, :NOM_UTIL, :STATDEMA, :NUMATTDI, :LIEN_PDF, :LIEN_IMG, :LIEN__QR,
                            :CODEOPER, :REGICOMM, :MATRREMO, :ANNEREMO, :CHAUTIRE
                        )";



                var now = DateTime.Now;
                var numepoli = !string.IsNullOrEmpty(d.r_requete_edition.r_num_police) ? (object)long.Parse(d.r_requete_edition.r_num_police) : DBNull.Value;
                var numeaven = !string.IsNullOrEmpty(d.r_requete_edition.r_num_avenant) ? (object)long.Parse(d.r_requete_edition.r_num_avenant) : 0;
                var codeIntermediare = !string.IsNullOrEmpty(d.r_requete_edition.r_code_intermediaire) ? (object)long.Parse(d.r_requete_edition.r_code_intermediaire) : DBNull.Value; ;

                var parameters = new Dictionary<string, object>
                    {
                          // Gestion de l'impression
                        { "IMPRATTE", "G" },
                        { "ATT_A_IM", "O" },
                         { "NATUATTE", "V" },
                        { "CODTYPDO", "AD" },
                         { "CODCATDO", "AD"},

                        { "CODEBRAN", 40 },
                          { "STATDEMA", "0" },
                        { "CODEOPER", "E" },
                         { "CODE_EDI", 100 },
                          { "MATIINFL", "N" },
                           { "FLGATTPR", "N" },

                        // Colonnes obligatoires
                        { "CODEINTE",  codeIntermediare},
                        { "INTATTLO", codeIntermediare},
                        { "CODINTGE", codeIntermediare },
                        { "NUMEPOLI", numepoli },
                        { "NUMEAVEN", numeaven },
                        { "CODERISQ", d.r_code_risque},

                        // Identification de l'attestation
                     //   { "IDENATTE", d.r_id },
                         { "NUMATTDI", $"{d.r_id}_{d.r_id}" },

                        // Dates
                        { "DATEFFAT", d.r_requete_edition.r_date_effet },
                        { "DATECHAT", d.r_requete_edition.r_date_echeance },
                        { "DATESOUS", d.r_requete_edition.r_date_souscription },
                        { "CREE__LE", now },

                      
                        // Nature et codes
                        { "NATURISQ", d.r_nature_risque },
                        { "NATUDOCU", d.r_nature_document},
                        { "CODGENAU", d.r_code_genre_auto },

                        // Branche et catégories
                        { "CATERISQ", d.r_cat_risque },
                        { "CODVILAT", d.r_code_ville_at},
                        { "IDENPARA", d.r_IDENPARA },

                        // Véhicule
                        { "MARQVEHI", d.r_marque_vehi },
                        { "TYPEVEHI", d.r_type_vehi },
                        { "NUMEIMMA", d.r_num_attestation ?? (object)DBNull.Value },
                        { "NUMECHAS", d.r_num_chassi  },
                        { "PUISVEHI", d.r_puis_vehi  },
                        { "POIDVEHI", d.r_poids_vehi },
                        { "CYLIVEHI", d.r_cylindre },
                        { "NOMBPLAC", d.r_nbre_place },
                        { "DATEENTR", d.r_date_entr },

                        // Remorque
                        { "MARQREMO", d.r_marque_remorque },
                        { "TYPEREMO", d.r_type_remorque },
                        { "CHASREMO", d.r_chassi_remorque },
                        { "MATRREMO", d.r_mat_remorque  },
                        { "ANNEREMO", d.r_annee_remorque },
                        { "CHAUTIRE", d.r_chautire },

                        // Assuré
                        { "CODEASSU", d.r_code_assure },
                        { "PROPATTE", d.r_nom_assure },
                        { "ADREATTE", d.r_adresse_assure },
                        { "CODEPROF", d.r_code_profession },

                        // Risque
                        { "ADRERISQ", d.r_adresse_assure  },
                        { "CODEVILL", d.r_code_ville},
                        { "LIBERISQ", d.r_lib_assure },
                        { "SEXERISQ", d.r_sexe_assure },
                        { "DATENAIS", d.r_date_naiss_assure},

                        // Permis de conduire
                        { "CODTYPPE",  d.r_type_permis },
                        { "NUMEPERM", d.r_num_permis },
                        { "DATDELPE", d.r_date_del_permis },
                        { "LIEUPERM", d.r_lieu_permis },

                        // Moteur
                        { "TYPEMOTE", d.r_type_moteur },
                        { "NUMEMOTE", d.r_num_moteur },

                        // Valeurs
                        { "VALEVENA", d.r_valeur_venale },
                        { "VALENEUF", d.r_valeur_neuf },


                        // Contacts
                        { "MAILATTE", d.r_mail_assure },
                        { "TELEATTE", d.r_tel_assure },
                        { "GENASSAT", d.r_genre_assure },

                        // Statut et opérateur
                      
                        { "CODUSAAU", d.r_code_usage },

                        // Codes additionnels
                        { "CODEZONE", d.r_code_zone },
                        { "CODZONTR", d.r_code_zone_tp },
                        { "COCASOPR", d.r_code_cat_sp },

                        // Dates supplémentaires
                        { "DATE_MEC", d.r_date_mec },

                        // Bordereaux
                        { "NUMEBORD", d.r_LIBPROAT },

                        // Libellés
                        { "LIBPROAT", d.r_LIBPROAT },
                        { "BOIPOSAT", d.r_boite_postale },
                        { "NUMATTRE", d.r_NUMATTRE },

                        // Utilisateur et modification
                        { "CREE_PAR", "APPLICATION" },
                        { "NOM_UTIL", "APPLICATION" },

                        // Liens de ressources
                        { "LIEN_PDF", d.r_lien_attestation ?? (object)DBNull.Value },
                        { "LIEN_IMG", d.r_lien_attestation ?? (object)DBNull.Value },
                        { "LIEN__QR", d.r_lien_attestation ?? (object)DBNull.Value  },

                        // Code QR
                        { "REGICOMM", d.r_rccm},

                    };

                int rowsAffected = 0;
                //   int rowsAffected = await _oracleService.ExecuteNonQueryAsync(insertQuery, parameters);


                d.r_atd_en_attente_synchro = false;
                d.r_atd_synchronise = true;
                _context.t_requete_edition_ligne.Update(d);

                await _context.SaveChangesAsync();

                _logger.LogInformation("Attestation insérée dans Oracle : {LicencePlate}. Lignes affectées: {Count}", d.r_num_attestation, rowsAffected);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de l'insertion de l'attestation dans Oracle pour {LicencePlate}", d.r_num_attestation);
                // Continuer le traitement même si l'insertion Oracle échoue

            }
        }

    }


}
