using System.Diagnostics;
using print_attestation.ContextDb;
using print_attestation.Model;

namespace print_attestation.Services
{
    /// <summary>
    /// Service de logging pour les requêtes et réponses vers l'API Asaci
    /// </summary>
    public class AsaciLoggingService
    {
        private readonly askContext _dbContext;
        private readonly ILogger<AsaciLoggingService> _logger;

        public AsaciLoggingService(askContext dbContext, ILogger<AsaciLoggingService> logger)
        {
            _dbContext = dbContext;
            _logger = logger;
        }

        /// <summary>
        /// Enregistre une requête/réponse Asaci dans la base de données
        /// </summary>
        public async Task LogAsaciRequestAsync(
            string requestId,
            string endpoint,
            string typeOperation,
            string methodeHttp,
            string requeteJson,
            string reponseJson,
            int codeHttp,
            long dureeMs,
            string erreur = null,
            RequeteEditionLogStatut statut = RequeteEditionLogStatut.SUCCES)
        {
            try
            {
                var log = new t_requete_edition_log
                {
                    r_request_id = requestId,
                    r_type_operation = typeOperation,
                    r_endpoint = endpoint,
                    r_methode_http = methodeHttp,
                    r_requete_json = requeteJson,
                    r_reponse_json = reponseJson,
                    r_code_http = codeHttp.ToString(),
                    r_duree_ms = dureeMs,
                    r_erreur = erreur,
                    r_statut = (RequeteEditionLogStatut?)statut,
                    r_created_at = DateTime.Now,
                    r_updated_at = DateTime.Now
                };

                await _dbContext.t_requete_edition_log.AddAsync(log);
                await _dbContext.SaveChangesAsync();

                _logger.LogInformation(
                    "Log Asaci enregistré: RequestId={RequestId}, Type={Type}, Endpoint={Endpoint}, Status={Status}",
                    requestId, typeOperation, endpoint, statut);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Erreur lors de l'enregistrement du log Asaci: RequestId={RequestId}, Type={Type}",
                    requestId, typeOperation);
                // Ne pas lever l'exception pour ne pas bloquer le traitement
            }
        }

        /// <summary>
        /// Enregistre une requête/réponse Asaci avec gestion implicite du timing
        /// </summary>
        public async Task LogAsaciRequestAsync(
            string requestId,
            string typeOperation,
            string endpoint,
            string methodeHttp,
            string requeteJson,
            string reponseJson,
            int codeHttp,
            Stopwatch stopwatch,
            string erreur = null,
            RequeteEditionLogStatut statut = RequeteEditionLogStatut.SUCCES)
        {
            await LogAsaciRequestAsync(
                requestId,
                typeOperation,
                endpoint,
                methodeHttp,
                requeteJson,
                reponseJson,
                codeHttp,
                stopwatch.ElapsedMilliseconds,
                erreur,
                statut);
        }
    }
}
