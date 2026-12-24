using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OracleApi.Services;
using Org.BouncyCastle.Ocsp;
using print_attestation.ContextDb;
using print_attestation.Dtos.General;
using print_attestation.Enum;
using print_attestation.Model;
using print_attestation.ScopeAttribute;
using print_attestation.Security;

namespace print_attestation.Controllers;

[Route("api/[controller]")]
[Authorize]
[RequireAnyScope(Scopes.administrateur)]
public class ChargementsController : ControllerBase
{
    private const int TailleLot = 50;
    private readonly askContext _context;
    private readonly IOracleService _oracle;
    private readonly ILogger<ChargementsController> _logger;
    private readonly string[] _caracteres;

    public ChargementsController(askContext context, IOracleService oracle,
        ILogger<ChargementsController> logger, IOptions<ParamAppSettings> settings)
    {
        _context = context;
        _oracle = oracle;
        _logger = logger;
        _caracteres = settings.Value.immatriculation.charactersToReplace ?? [];
    }

    [HttpPost("synchronisation-orass")]
    public async Task<IActionResult> SynchroniserOrass(CancellationToken cancellationToken)
    {
        const string quittanceSql = @"SELECT q.NUMEQUIT, q.CODEINTE, q.NUMEPOLI, NVL(q.NUMEAVEN, 0) AS NUMEAVEN, q.DATEEFFE, q.DATEECHE
            FROM QUITTANCE q WHERE q.NUMEQUIT = :numQuittance";

        const string risquesSql = @"SELECT vr.CODERISQ, vr.CATERISQ, vr.CODGENAU, vr.NUMEIMMA,
            vr.NUMECHAS, vr.POIDVEHI, vr.PUISVEHI, vr.CYLIVEHI, vr.CODUSAAU,
            vr.CODTYPPE, vr.NUMEPERM, vr.DATDELPE, vr.LIEUPERM, vr.MARQVEHI,
            vr.TYPEVEHI, vr.TYPEMOTE, vr.NUMEMOTE, vr.NOMBPLAC, vr.DATEENTR, vr.DATE_MEC,
            vr.CAPRIS01, vr.CAPRIS02, vr.CODZONTR, vr.CODEZONE, vr.NUMATTRE,
            vr.MARQREMO, vr.TYPEREMO, vr.CHASREMO, vr.MATRREMO, vr.ANNEREMO, vr.CHAUTIRE,
            vr.SEXERISQ, vr.LIBERISQ, q.CODEINTE, q.CODEASSU,
            s.COCASOPR, s.GENRASSU, s.CODEPROF, s.REGICOMM, s.MAILASSU,
            NVL(s.TELPORAS, s.TELEASSU) AS TELEPHONE,
            TRIM(s.RAISSOCI || ' ' || s.PRENASSU) AS NOM_SOUSCRIPTEUR,
            NVL(vr.LIBERISQ, s.RAISSOCI || ' ' || s.PRENASSU) AS NOM_ASSURE
            FROM QUITTANCE q
            JOIN RISQUE vr ON q.CODEINTE = vr.CODEINTE AND q.NUMEPOLI = vr.NUMEPOLI
                AND NVL(q.NUMEAVEN, 0) = NVL(vr.AVENMODI, 0)
            LEFT JOIN ASSURE s ON s.CODEASSU = q.CODEASSU
            WHERE q.NUMEQUIT = :numQuittance";

        var erreurs = new List<object>();
        int demandesMisesAJour = 0, lignesMisesAJour = 0, dernierId = 0;
        _logger.LogInformation("Synchronisation ORASS lancée par {Utilisateur}", User.Identity?.Name);
        try
        {


            var statutsANePasSuivre = new[]
    {
            STATUT_SOUSCRIPTION.A_CORRIGER,
            STATUT_SOUSCRIPTION.EXPIRE,
            STATUT_SOUSCRIPTION.ERREUR_TRANSMISSION,
        };



            //  var dernierIdInitial = await _context.t_requete_edition.MaxAsync(x => (int?)x.r_id, cancellationToken) ?? 0;
            var dernierIdInitial = await _context.t_requete_edition
    .Where(x => x.r_date_effet == null && !statutsANePasSuivre.Contains(x.r_statut_asaci))
    .MaxAsync(x => (int?)x.r_id, cancellationToken) ?? 0;



            while (dernierId < dernierIdInitial)
            {
                var demandes = await _context.t_requete_edition
                    .Include(x => x.r_requete_edition_ligne)
                    .Where(x => x.r_id > dernierId && x.r_id <= dernierIdInitial && x.r_date_effet == null && !statutsANePasSuivre.Contains(x.r_statut_asaci))
                    .OrderBy(x => x.r_id).Take(TailleLot).ToListAsync(cancellationToken);
                if (demandes.Count == 0) break;

                foreach (var demande in demandes)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    dernierId = demande.r_id;
                    try
                    {
                        if (!long.TryParse(demande.r_num_quittance, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numero))
                            throw new SynchronisationException("Numéro de quittance absent ou invalide.");

                        var parametres = new Dictionary<string, object> { ["numQuittance"] = numero };
                        var quittances = await _oracle.ExecuteQueryAsync(quittanceSql, parametres);
                        if (quittances.Count != 1)
                        {
                            demande.r_statut_asaci = STATUT_SOUSCRIPTION.EXPIRE;
                           _context.t_requete_edition.Update(demande);

                            await _context.SaveChangesAsync(cancellationToken);
                            throw new SynchronisationException($"Quittance ORASS introuvable ou non unique ({quittances.Count} résultat(s)).");
                        }

                        var quittance = quittances[0];
                        VerifierIdentifiant(demande.r_code_intermediaire, Texte(quittance, "CODEINTE"), "intermédiaire");
                        VerifierIdentifiant(demande.r_num_police, Texte(quittance, "NUMEPOLI"), "police");
                        VerifierIdentifiant(demande.r_num_avenant, Texte(quittance, "NUMEAVEN"), "avenant");

                        var risques = await _oracle.ExecuteQueryAsync(risquesSql, parametres);
                        var correspondances = new List<(t_requete_edition_ligne ligne, Dictionary<string, object> risque)>();
                        foreach (var ligne in demande.r_requete_edition_ligne ?? Array.Empty<t_requete_edition_ligne>())
                        {
                            if (string.IsNullOrEmpty(ligne.r_nature_risque))
                                ligne.r_nature_risque = "V";

                                if (!long.TryParse(ligne.r_code_risque, NumberStyles.Integer, CultureInfo.InvariantCulture, out var code))
                                throw new SynchronisationException($"Ligne {ligne.r_id} : code risque absent ou invalide.");
                            if (ligne.r_nature_risque != "V" && ligne.r_nature_risque != "R")
                                throw new SynchronisationException($"Ligne {ligne.r_id} : nature de risque inconnue.");
                            var matches = risques.Where(r => long.TryParse(Texte(r, "CODERISQ"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var candidat) && candidat == code).ToList();
                            if (matches.Count != 1)
                                throw new SynchronisationException($"Ligne {ligne.r_id} : risque ORASS introuvable ou non unique ({matches.Count} résultat(s)).");
                            if (ligne.r_nature_risque == "R" && string.IsNullOrWhiteSpace(Texte(matches[0], "MATRREMO")))
                                throw new SynchronisationException($"Ligne {ligne.r_id} : remorque ORASS introuvable.");
                            correspondances.Add((ligne, matches[0]));
                        }

                        demande.r_code_intermediaire = Texte(quittance, "CODEINTE");
                        demande.r_num_police = Texte(quittance, "NUMEPOLI");
                        demande.r_num_avenant = Texte(quittance, "NUMEAVEN");
                        demande.r_date_effet = Date(quittance, "DATEEFFE");
                        var echeance = Date(quittance, "DATEECHE");
                        demande.r_date_echeance = echeance.HasValue && (!demande.r_date_effet.HasValue || demande.r_date_effet.Value < echeance.Value.AddMonths(1))
                            ? echeance.Value.AddDays(1) : echeance;
                        foreach (var (ligne, risque) in correspondances) MettreAJourLigne(ligne, risque);
                        await _context.SaveChangesAsync(cancellationToken);
                        demandesMisesAJour++;
                        lignesMisesAJour += correspondances.Count;
                    }
                    catch (SynchronisationException ex)
                    {
                        var entree = _context.Entry(demande);
                        entree.CurrentValues.SetValues(entree.OriginalValues);
                        foreach (var ligne in demande.r_requete_edition_ligne ?? Array.Empty<t_requete_edition_ligne>())
                        {
                            var entreeLigne = _context.Entry(ligne);
                            entreeLigne.CurrentValues.SetValues(entreeLigne.OriginalValues);
                        }
                        _logger.LogWarning("Synchronisation ORASS refusée pour la demande {DemandeId} : {Raison}", demande.r_id, ex.Message);
                        erreurs.Add(new { demandeId = demande.r_id, raison = ex.Message });
                    }
                }
                _context.ChangeTracker.Clear();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Synchronisation ORASS interrompue après {Demandes} demandes et {Lignes} lignes", demandesMisesAJour, lignesMisesAJour);
            return StatusCode(ex is OracleNetworkException ? 503 : 500, new
            {
                message = "Synchronisation interrompue ; les demandes précédemment mises à jour restent enregistrées.",
                demandesMisesAJour, lignesMisesAJour, dernierId, erreurs
            });
        }

        return StatusCode(erreurs.Count == 0 ? 200 : 207, new { demandesMisesAJour, lignesMisesAJour, erreurs });
    }

    private void RemplirSiVide<T>(T? valeurActuelle, Action<T> affectation, T? nouvelleValeur)
    {
        if (valeurActuelle == null ||
            (valeurActuelle is string s && string.IsNullOrWhiteSpace(s)))
        {
            if (nouvelleValeur != null)
                affectation(nouvelleValeur);
        }
    }

    private void MettreAJourLigne(t_requete_edition_ligne ligne, Dictionary<string, object> risque)
    {
        bool remorque = ligne.r_nature_risque == "R";

        string? immatriculation = Texte(risque, remorque ? "MATRREMO" : "NUMEIMMA");

        RemplirSiVide(ligne.r_numero_immatriculation,
            v => ligne.r_numero_immatriculation = v,
            remorque ? immatriculation?.Trim() :
            immatriculation == null ? null : askController.ReplaceString(immatriculation, _caracteres));

        RemplirSiVide(ligne.r_code_int_ge, v => ligne.r_code_int_ge = v, Texte(risque, "CODEINTE"));
        RemplirSiVide(ligne.r_cat_risque, v => ligne.r_cat_risque = v, Texte(risque, "CATERISQ"));
        RemplirSiVide(ligne.r_code_genre_auto, v => ligne.r_code_genre_auto = v, remorque ? "RM" : Texte(risque, "CODGENAU"));
        RemplirSiVide(ligne.r_num_chassi, v => ligne.r_num_chassi = v, Texte(risque, remorque ? "CHASREMO" : "NUMECHAS"));

        RemplirSiVide(ligne.r_poids_vehi, v => ligne.r_poids_vehi = v, Nombre(risque, remorque ? "CHAUTIRE" : "POIDVEHI"));
        RemplirSiVide(ligne.r_puis_vehi, v => ligne.r_puis_vehi = v, Nombre(risque, "PUISVEHI"));
        RemplirSiVide(ligne.r_cylindre, v => ligne.r_cylindre = v, Nombre(risque, "CYLIVEHI"));

        RemplirSiVide(ligne.r_valeur_neuf, v => ligne.r_valeur_neuf = v, Nombre(risque, "CAPRIS01"));
        RemplirSiVide(ligne.r_valeur_venale, v => ligne.r_valeur_venale = v, Nombre(risque, "CAPRIS02"));

        RemplirSiVide(ligne.r_code_usage, v => ligne.r_code_usage = v, Texte(risque, "CODUSAAU"));
        RemplirSiVide(ligne.r_type_permis, v => ligne.r_type_permis = v, Texte(risque, "CODTYPPE"));
        RemplirSiVide(ligne.r_num_permis, v => ligne.r_num_permis = v, Texte(risque, "NUMEPERM"));
        RemplirSiVide(ligne.r_date_del_permis, v => ligne.r_date_del_permis = v, Date(risque, "DATDELPE"));

        RemplirSiVide(ligne.r_lieu_permis, v => ligne.r_lieu_permis = v, Texte(risque, "LIEUPERM"));
        RemplirSiVide(ligne.r_marque_vehi, v => ligne.r_marque_vehi = v, Texte(risque, remorque ? "MARQREMO" : "MARQVEHI"));
        RemplirSiVide(ligne.r_type_vehi, v => ligne.r_type_vehi = v, Texte(risque, remorque ? "TYPEREMO" : "TYPEVEHI"));

        RemplirSiVide(ligne.r_type_moteur, v => ligne.r_type_moteur = v, Texte(risque, "TYPEMOTE"));
        RemplirSiVide(ligne.r_num_moteur, v => ligne.r_num_moteur = v, Texte(risque, "NUMEMOTE"));
        RemplirSiVide(ligne.r_nbre_place, v => ligne.r_nbre_place = v, remorque ? 1 : Entier(risque, "NOMBPLAC"));

        RemplirSiVide(ligne.r_date_entr, v => ligne.r_date_entr = v, Date(risque, "DATEENTR"));
        RemplirSiVide(ligne.r_date_mec, v => ligne.r_date_mec = v, Date(risque, remorque ? "ANNEREMO" : "DATE_MEC"));

        RemplirSiVide(ligne.r_code_cat_sp, v => ligne.r_code_cat_sp = v, Texte(risque, "COCASOPR"));
        RemplirSiVide(ligne.r_code_zone_tp, v => ligne.r_code_zone_tp = v, Texte(risque, "CODZONTR"));
        RemplirSiVide(ligne.r_code_zone, v => ligne.r_code_zone = v, Texte(risque, "CODEZONE"));

        RemplirSiVide(ligne.r_chassi_remorque, v => ligne.r_chassi_remorque = v, Texte(risque, "CHASREMO"));
        RemplirSiVide(ligne.r_marque_remorque, v => ligne.r_marque_remorque = v, Texte(risque, "MARQREMO"));
        RemplirSiVide(ligne.r_type_remorque, v => ligne.r_type_remorque = v, Texte(risque, "TYPEREMO"));
        RemplirSiVide(ligne.r_mat_remorque, v => ligne.r_mat_remorque = v, Texte(risque, "MATRREMO"));

        RemplirSiVide(ligne.r_annee_remorque, v => ligne.r_annee_remorque = v, Date(risque, "ANNEREMO"));

      
        RemplirSiVide(ligne.r_chautire, v => ligne.r_chautire = v, Texte(risque, "CHAUTIRE"));
        RemplirSiVide(ligne.r_NUMATTRE, v => ligne.r_NUMATTRE = v, Texte(risque, "NUMATTRE"));

        RemplirSiVide(ligne.r_code_assure, v => ligne.r_code_assure = v, Texte(risque, "CODEASSU"));
        RemplirSiVide(ligne.r_nom_souscripteur, v => ligne.r_nom_souscripteur = v, Texte(risque, "NOM_SOUSCRIPTEUR"));
        RemplirSiVide(ligne.r_nom_assure, v => ligne.r_nom_assure = v, Texte(risque, "NOM_ASSURE"));
        RemplirSiVide(ligne.r_lib_assure, v => ligne.r_lib_assure = v, Texte(risque, "LIBERISQ"));
        RemplirSiVide(ligne.r_sexe_assure, v => ligne.r_sexe_assure = v, Texte(risque, "SEXERISQ"));
        RemplirSiVide(ligne.r_tel_assure, v => ligne.r_tel_assure = v, Texte(risque, "TELEPHONE"));
        RemplirSiVide(ligne.r_mail_assure, v => ligne.r_mail_assure = v, Texte(risque, "MAILASSU"));
        RemplirSiVide(ligne.r_genre_assure, v => ligne.r_genre_assure = v, Texte(risque, "GENRASSU"));
        RemplirSiVide(ligne.r_code_profession, v => ligne.r_code_profession = v, Texte(risque, "CODEPROF"));
        RemplirSiVide(ligne.r_rccm, v => ligne.r_rccm = v, Texte(risque, "REGICOMM"));
    }
    private static string? Texte(Dictionary<string, object> row, string colonne) =>
        row.TryGetValue(colonne, out var valeur) && valeur != null && valeur != DBNull.Value
            ? Convert.ToString(valeur, CultureInfo.InvariantCulture) : null;

    private static DateTime? Date(Dictionary<string, object> row, string colonne) =>
        row.TryGetValue(colonne, out var valeur) && valeur != null && valeur != DBNull.Value
            ? Convert.ToDateTime(valeur, CultureInfo.InvariantCulture) : null;

    private static decimal? Nombre(Dictionary<string, object> row, string colonne) =>
        row.TryGetValue(colonne, out var valeur) && valeur != null && valeur != DBNull.Value
            ? Convert.ToDecimal(valeur, CultureInfo.InvariantCulture) : null;

    private static int? Entier(Dictionary<string, object> row, string colonne)
    {
        var valeur = Nombre(row, colonne);
        if (valeur.HasValue && (valeur != decimal.Truncate(valeur.Value) || valeur < int.MinValue || valeur > int.MaxValue))
            throw new SynchronisationException($"La valeur ORASS de {colonne} n'est pas un entier valide.");
        return valeur.HasValue ? decimal.ToInt32(valeur.Value) : null;
    }

    private static void VerifierIdentifiant(string? local, string? orass, string libelle)
    {
        if (string.IsNullOrWhiteSpace(local)) return;
        if (!decimal.TryParse(local, NumberStyles.Integer, CultureInfo.InvariantCulture, out var valeurLocale) ||
            !decimal.TryParse(orass, NumberStyles.Integer, CultureInfo.InvariantCulture, out var valeurOrass) || valeurLocale != valeurOrass)
            throw new SynchronisationException($"Identifiant {libelle} incohérent entre la demande et ORASS.");
    }

    private sealed class SynchronisationException(string message) : Exception(message);
}
