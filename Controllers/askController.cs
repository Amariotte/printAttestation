using System.Data;
using System.Globalization;
using System.Net;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using ClosedXML.Excel;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using OracleApi.Services;
using print_attestation.ContextDb;
using print_attestation.Dtos;
using print_attestation.Dtos.AsaciDto.Request;
using print_attestation.Dtos.AsaciDto.Response;
using print_attestation.Dtos.General;
using print_attestation.Dtos.Request;
using print_attestation.Dtos.Response;
using print_attestation.Enum;
using print_attestation.Model;
using print_attestation.ScopeAttribute;
using print_attestation.Security;
using print_attestation.Services;
using print_attestation.Services.print_attestation.Services;
using QuestPDF;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;



namespace print_attestation.Controllers
{
    [Route("api/[controller]")]

    public class askController : ControllerBase
    {
        private readonly IWebHostEnvironment _env;

        private readonly askContext _dbContext;

        private readonly IConfiguration _configuration;
        private readonly ServiceAsaci _ServiceAsaci;
        private readonly ParamMessage _paramdata;
        private readonly ILogger<askController> _logger;
        private readonly IOracleService _oracleService;
        private readonly TraceService _traceService;
        private readonly ZipJobManager _manager;
        private readonly ZipAttestationService _service;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ParamAppSettings _param_app_settings;
        private readonly StatutSouscriptionService _statutService;

        private readonly ParamAsaci _paramAsaciData;

        private readonly IMapper _mapper;

        //private readonly ILogger _logger;
        public askController(askContext askContext, TraceService traceService, ServiceAsaci ServiceAsaci,
            IOptions<ParamMessage> paramdata, IOptions<ParamAppSettings> param_app_settings, IOptions<ParamAsaci> paramAsaciData, IConfiguration configuration,
            IWebHostEnvironment env, ILogger<askController> logger, IOracleService oracleService,
         ZipJobManager manager,
       ZipAttestationService service, IServiceScopeFactory scopeFactory, IMapper mapper, StatutSouscriptionService statutService)
        {
            _configuration = configuration;
            _ServiceAsaci = ServiceAsaci;
            _env = env;
            _paramdata = paramdata.Value;
            _paramAsaciData = paramAsaciData.Value;
            _param_app_settings = param_app_settings.Value;
            _logger = logger;
            _dbContext = askContext;
            _oracleService = oracleService;
            _traceService = traceService;
            _manager = manager;
            _service = service;
            _scopeFactory = scopeFactory;
            _mapper = mapper;
            _statutService = statutService;



        }




        [NonAction]
        public t_user GetInfoUser()
        {
            if (HttpContext.Items.ContainsKey("User"))
            {
                return (t_user)HttpContext.Items["User"];
            }
            else
            {
                return null;
            }
        }


        [NonAction]
        public string GetWebRoot()
        {
            var webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
         ? Path.Combine(_env.ContentRootPath, "wwwroot")
         : _env.WebRootPath;

            return webRoot;
        }



        #region Attestation
        [Authorize]
        [HttpPost("attestations/{type}/jobs")]
        public async Task<IActionResult> CreateJobsByType(string type, [FromBody] List<string> numAttestations)
        {
            if (numAttestations == null || !numAttestations.Any())
                return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Au moins un numéro d'attestation est requis", instance: HttpContext.Request.Path));

            t_user? dataUser = GetInfoUser();

            if (dataUser == null)
                return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));

            var nums = numAttestations
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct()
                .ToList();


            var job = _manager.Create(nums);
            job.CancellationTokenSource = new System.Threading.CancellationTokenSource();

            var jobType = (type ?? "").Trim().ToLowerInvariant();
            if (jobType != "atd" && jobType != "cedeao" && jobType != "atd_cedeao")
            {
                return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Type de tâche invalide (atd|cedeao|atd_cedeao)", instance: HttpContext.Request.Path));
            }

            switch (jobType)
            {
                case "cedeao":
                    await _traceService.TraceActionAsync(TYPE_ACTION.GENERATION_CEDEAO_ZIP, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Génération de l'archive de {numAttestations.Count} cedeao : ID = {job.r_job_id}");
                    break;

                case "atd":
                    await _traceService.TraceActionAsync(TYPE_ACTION.GENERATION_ATD_ZIP, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Génération de l'archive de {numAttestations.Count} attestation(s) : ID = {job.r_job_id}");
                    break;
                case "atd_cedeao":
                    await _traceService.TraceActionAsync(TYPE_ACTION.GENERATION_ATD_CEDEAO_ZIP, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Génération de l'archive de {numAttestations.Count} attestation(s) : ID = {job.r_job_id}");
                    break;
                default:
                    // Cas par défaut
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Type de tâche invalide (atd|cedeao|atd_cedeao)", instance: HttpContext.Request.Path));
            }




            job.r_created_by = dataUser.r_id;
            job.r_user_id_fk = dataUser.r_id;
            job.r_status = STATUT_JOB.RUNNING;
            job.r_total = nums.Count;
            job.r_type = jobType.ToUpperInvariant();

            if (job.r_type == TYPE_JOB.atd_cedeao.ToString().ToUpperInvariant())
            {
                job.r_total = nums.Count * 2;
            }

            _dbContext.t_job.Add(job);
            await _dbContext.SaveChangesAsync();



            // lancer le job
            _ = Task.Run(async () =>
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var svc = scope.ServiceProvider.GetRequiredService<ZipAttestationService>();


                    switch (jobType)
                    {
                        case "cedeao":
                            await svc.GenerateZipCEDEAO(job);
                            break;

                        case "atd":
                            await svc.GenerateZipATD(job);
                            break;
                        case "atd_cedeao":
                            await svc.GenerateZipATDAndCEDEAO(job);
                            break;
                    }



                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur dans le job de génération ZIP");
                }
            });


            return Ok(new { jobId = job.r_job_id });
        }


        [Authorize]
        [HttpGet("attestations/jobs/events/{id}")]
        public async Task GetZipEvents(string id)
        {
            Response.ContentType = "text/event-stream";
            Response.Headers["Cache-Control"] = "no-cache";
            Response.Headers["Connection"] = "keep-alive";

            var job = _manager.Get(id);

            if (job == null)
            {
                Response.StatusCode = 404;
                await Response.WriteAsync("data: {\"error\":\"Job non trouvé\"}\n\n");
                return;
            }

            var reader = job.Events.Reader;

            while (await reader.WaitToReadAsync())
            {
                while (reader.TryRead(out var ev))
                {
                    var json = JsonConvert.SerializeObject(ev);
                    await Response.WriteAsync($"data: {json}\n\n");
                    await Response.Body.FlushAsync();
                }

                if (job.r_status != STATUT_JOB.RUNNING && reader.Count == 0)
                    break;
            }
        }

        [Authorize]

        [HttpGet("attestations/jobs")]
        public async Task<IActionResult> ListJobs([FromQuery] int page = 1, [FromQuery] int limit = 20, [FromQuery] string? type = null, [FromQuery] int? status = null)
        {

            var userConnecte = GetInfoUser();
            if (userConnecte == null)
                return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));


            var pagination = new PaginationParams(page, limit);

            var baseQuery = _dbContext.t_job.AsQueryable();


            if (!User.HasScope(Scopes.administrateur))
            {

                if (User.HasScope(Scopes.responsable_reseau)) // Voir pour tout les utilisateurs sauf les administrateurs
                {
                    baseQuery = baseQuery.Where(u => ((u.r_user.r_type != TYPE_UTILISATEUR.ADMINISTRATEUR) || (u.r_user_id_fk != null && u.r_user_id_fk == userConnecte.r_id)));
                }
                else if (User.HasScope(Scopes.bureau_direct)) // Voir pour tout les utilisateurs de son bureau et pour lui meme
                {
                    baseQuery = baseQuery.Where(u => ((u.r_user.r_site.r_id == userConnecte.r_site_id_fk) || (u.r_user_id_fk != null && u.r_user_id_fk == userConnecte.r_id)));
                }
                else if (User.HasScope(Scopes.responsable_intermediaire)) // Voir pour tout les utilisateurs de son bureau et pour lui meme
                {
                    baseQuery = baseQuery.Where(u => ((u.r_user.r_site.r_id == userConnecte.r_site_id_fk) || (u.r_user_id_fk != null && u.r_user_id_fk == userConnecte.r_id)));
                }
                else // Voir uniquement pour lui meme
                {
                    baseQuery = baseQuery.Where(u => ((u.r_user_id_fk != null && u.r_user_id_fk == userConnecte.r_id)));
                }

            }


            // Filtre par statut si fourni (valeurs : RUNNING, COMPLETED, CANCELLED)
            if (status > 0)
            {
                baseQuery = baseQuery.Where(x => (int)x.r_status == status);
            }

            // Filtre par type si fourni (atd|cedeao)
            if (!string.IsNullOrWhiteSpace(type))
            {
                var t = type.Trim();
                baseQuery = baseQuery.Where(x => x.r_type == type);
            }


            var total = await baseQuery.CountAsync();


            var jobsDto = await baseQuery
                .OrderByDescending(x => x.r_created_at)
                .Skip((pagination.page - 1) * pagination.limit)
                .Take(pagination.limit)
                .ProjectTo<jobReponseDto>(_mapper.ConfigurationProvider)
                .ToListAsync();


            return Ok(PaginatedResponse<jobReponseDto>.Create(jobsDto, total, pagination.page, pagination.limit));

        }


        [Authorize]
        [HttpGet("attestations/jobs/{jobId}")]
        public async Task<IActionResult> GetJobDetail(string jobId)
        {
            var userConnecte = GetInfoUser();
            if (userConnecte == null)
                return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));

            var jobRec = await _dbContext.t_job.FirstOrDefaultAsync(x => x.r_job_id == jobId);
            if (jobRec == null)
                return NotFound(GeneraleRetour.BuildNotFound(detail: "Job introuvable", instance: HttpContext.Request.Path));



            if (!(await HasAccessToJob(jobRec, userConnecte)))
                return StatusCode(403, GeneraleRetour.BuildForbid(instance: HttpContext.Request.Path, detail: "Accès refusé"));


            var jobsDto = _mapper.Map<jobReponseDto>(jobRec);

            return Ok(jobsDto);
        }


        [Authorize]
        [HttpPost("attestations/jobs/{jobId}/cancel")]
        public async Task<IActionResult> StopJob(string jobId)
        {
            var user = GetInfoUser();
            if (user == null)
                return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));

            var jobRec = await _dbContext.t_job.FirstOrDefaultAsync(x => x.r_job_id == jobId);
            if (jobRec == null)
                return NotFound(GeneraleRetour.BuildNotFound(detail: "Job introuvable", instance: HttpContext.Request.Path));



            if (!(await HasAccessToJob(jobRec, user)))
                return StatusCode(403, GeneraleRetour.BuildForbid(detail: "Accès refusé", instance: HttpContext.Request.Path));

            // arrêter le job en mémoire
            var job = _manager.Get(jobId);
            if (job != null)
            {
                job.Stop();
                try
                {
                    await job.Events.Writer.WriteAsync(new { type = "stopped", data = new { message = "Job arrêté par l'utilisateur" } });
                }
                catch { }
            }

            jobRec.r_status = STATUT_JOB.CANCELLED;
            jobRec.r_is_active = false;
            _dbContext.Update(jobRec);
            await _dbContext.SaveChangesAsync();


            await _traceService.TraceActionAsync(TYPE_ACTION.ANNULATION_GENERATION_ZIP, userId: user.r_id, userEmail: user.r_email, description: $"Annulation de la génération de la tâche : {jobRec.r_job_id}");


            return Ok(new { success = true });
        }



        /// <summary>
        /// Convertit une chaîne Base64 en tableau de bytes (image)

        /// <summary>
        /// Sauvegarde une image Base64 sur le disque et retourne le chemin
        /// </summary>


        [Authorize]
        [HttpGet("attestations/{cleRechercheEncode}")]
        public async Task<IActionResult> GetAttestation(string cleRechercheEncode, [FromQuery] int page = 1, [FromQuery] int limit = 10, [FromQuery] string status = "", [FromQuery] string dateDebut = "", [FromQuery] string dateFin = "")
        {
            string _desc_route = "Obtenir une attestation";

            try
            {

                t_user dataUser = GetInfoUser();


                string cleRecherche = WebUtility.UrlDecode(cleRechercheEncode);


                await _traceService.TraceActionAsync(
                  TYPE_ACTION.RECHERCHE_ATTESTATION,
                  userId: dataUser.r_id,
                  userEmail: dataUser.r_email,
                  description: $"Recherche d'attestation : recherche = {cleRecherche}");

                if (string.IsNullOrWhiteSpace(cleRecherche))
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Le numéro de l'attestation est requis", instance: HttpContext.Request.Path));

                // Validation de sécurité pour éviter les injections SQL
                if (!Tools.Tools.IsValidSearchKey(cleRecherche))
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Format de recherche invalide", instance: HttpContext.Request.Path));


                var pagination = new PaginationParams(page, limit);


                string statutSql = "";
                string codeInteSql = "";
                string dateSql = "";

                DateTime? parsedDateDebut = null;
                DateTime? parsedDateFin = null;

                if (!string.IsNullOrWhiteSpace(dateDebut))
                {
                    if (!DateTime.TryParse(dateDebut, out var dDebut))
                        return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Format dateDebut invalide", instance: HttpContext.Request.Path));

                    parsedDateDebut = dDebut.Date;
                }

                if (!string.IsNullOrWhiteSpace(dateFin))
                {
                    if (!DateTime.TryParse(dateFin, out var dFin))
                        return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Format dateFin invalide", instance: HttpContext.Request.Path));

                    parsedDateFin = dFin.Date;
                }

                if (parsedDateDebut.HasValue && parsedDateFin.HasValue && parsedDateDebut.Value > parsedDateFin.Value)
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "dateDebut ne peut pas être supérieure à dateFin", instance: HttpContext.Request.Path));

                if (parsedDateDebut.HasValue && !parsedDateFin.HasValue)
                    dateSql = " AND TRUNC(a.CREE__LE) >= TRUNC(:dateDebut)";
                else if (!parsedDateDebut.HasValue && parsedDateFin.HasValue)
                    dateSql = " AND TRUNC(a.CREE__LE) <= TRUNC(:dateFin)";
                else if (parsedDateDebut.HasValue && parsedDateFin.HasValue)
                    dateSql = " AND TRUNC(a.CREE__LE) BETWEEN TRUNC(:dateDebut) AND TRUNC(:dateFin)";

                var caracteres = _param_app_settings.immatriculation.charactersToReplace ?? [];

                var numeImmaSql = SqlReplace("a.NUMEIMMA", caracteres);
                var cleRechercheSql = SqlReplace(":cleRecherche", caracteres);

                if (status == "VALIDE")
                {
                    statutSql = " AND TRUNC(a.DATECHAT) >= TRUNC(SYSDATE)";
                }
                else if (status == "EXPIREE")
                {
                    statutSql = " AND TRUNC(a.DATECHAT) < TRUNC(SYSDATE)";
                }


                if (User.HasScope(Scopes.utilisateur) || User.HasScope(Scopes.responsable_intermediaire)) // Uniquement le site de l'utilisateur connecté
                {
                    codeInteSql = " AND a.CODEINTE =:codeInte";
                }


                // Requête SQL pour compter le nombre total d'attestations correspondant à la recherche
                string _sqlCount = @"SELECT count(*) AS nb
                                        FROM attestation_risque a LEFT JOIN intermediaire i ON a.CODEINTE = i.CODEINTE
                                        WHERE (a.LIEN_PDF IS NOT NULL OR a.LIEN_IMG IS NOT NULL OR a.LIEN__QR IS NOT NULL)
                                          AND ( UPPER(TRIM(a.NUMEIMMA)) = UPPER(:cleRecherche) OR UPPER({numeImmaSql}) = UPPER({cleRechercheSql}) OR UPPER(TRIM(a.NUMECHAS)) = UPPER(:cleRecherche) OR TRIM(a.NUMATTDI) = UPPER(:cleRecherche) OR UPPER(TO_CHAR(a.NUMEPOLI)) = UPPER(:cleRecherche) OR UPPER(TO_CHAR(a.CODEINTE)) || '/' || UPPER(TRIM(TO_CHAR(a.NUMEPOLI))) = UPPER(:cleRecherche))
                                           {statutSql}{codeInteSql}{dateSql}";
                _sqlCount = _sqlCount.Replace("{statutSql}", statutSql);
                _sqlCount = _sqlCount.Replace("{codeInteSql}", codeInteSql);
                _sqlCount = _sqlCount.Replace("{dateSql}", dateSql);
                _sqlCount = _sqlCount.Replace("{numeImmaSql}", numeImmaSql);
                _sqlCount = _sqlCount.Replace("{cleRechercheSql}", cleRechercheSql);

                // Requête SQL sécurisée avec pagination Oracle (ROWNUM)
                int offset = (page - 1) * limit;
                string _sql = @"SELECT * FROM (
                                    SELECT t.*, ROWNUM rn
                                    FROM (
                                        SELECT TO_CHAR(a.CODEINTE) || '/' || TO_CHAR(a.NUMEPOLI) AS NUMEPOLI,
                                               a.DATEFFAT,a.DATECHAT,a.MARQVEHI,a.TYPEVEHI,a.NUMEIMMA,a.NUMECHAS,
                                               a.PROPATTE,a.NUMATTDI,a.LIEN_PDF,a.LIEN__QR,a.LIEN_IMG,a.CODEINTE,
                                               i.RAISOCIN,a.CREE__LE,
                                         CASE WHEN TRUNC(a.DATECHAT) >= TRUNC(SYSDATE) THEN 'ACTIVE' ELSE 'EXPIREE' END AS STATUT
                                        FROM attestation_risque a 
                                        LEFT JOIN intermediaire i ON a.CODEINTE = i.CODEINTE
                                        WHERE (a.LIEN_PDF IS NOT NULL OR a.LIEN_IMG IS NOT NULL OR a.LIEN__QR IS NOT NULL)
                                          AND (UPPER(TRIM(a.NUMEIMMA)) = UPPER(:cleRecherche) OR UPPER(TRIM(a.NUMECHAS)) = UPPER(:cleRecherche) OR 
                                               UPPER(TRIM(a.NUMATTDI)) = UPPER(:cleRecherche) OR UPPER(TO_CHAR(a.NUMEPOLI)) = :cleRecherche OR
                                               UPPER({numeImmaSql}) = UPPER({cleRechercheSql}) OR
                                               UPPER(TO_CHAR(a.CODEINTE)) || '/' || UPPER(TRIM(TO_CHAR(a.NUMEPOLI))) = UPPER(:cleRecherche))
                                            {statutSql}{codeInteSql}{dateSql}
                                        ORDER BY a.CREE__LE DESC, a.DATECHAT DESC, a.DATEFFAT DESC
                                    ) t
                                    WHERE ROWNUM <= :maxRow
                                )
                                WHERE rn > :offset";

                _sql = _sql.Replace("{statutSql}", statutSql);
                _sql = _sql.Replace("{codeInteSql}", codeInteSql);
                _sql = _sql.Replace("{dateSql}", dateSql);
                _sql = _sql.Replace("{numeImmaSql}", numeImmaSql);
                _sql = _sql.Replace("{cleRechercheSql}", cleRechercheSql);

                // Paramètres pour la requête COUNT
                var countParameters = new Dictionary<string, object>
                {
                    { ":cleRecherche", cleRecherche }
                };


                // Paramètres pour la requête paginée
                var parameters = new Dictionary<string, object>
                {
                    { ":cleRecherche", cleRecherche },
                    { ":offset", offset },
                    { ":maxRow", offset + limit }
                };

                if (!string.IsNullOrWhiteSpace(codeInteSql))
                {
                    string codeInte = dataUser.r_site != null ? dataUser.r_site.r_code : string.Empty;
                    parameters.Add(":codeInte", codeInte);
                    countParameters.Add(":codeInte", codeInte);
                }

                if (parsedDateDebut.HasValue)
                {
                    parameters.Add(":dateDebut", parsedDateDebut.Value);
                    countParameters.Add(":dateDebut", parsedDateDebut.Value);
                }

                if (parsedDateFin.HasValue)
                {
                    parameters.Add(":dateFin", parsedDateFin.Value);
                    countParameters.Add(":dateFin", parsedDateFin.Value);
                }

                var rowsCount = await _oracleService.ExecuteQueryAsync(_sqlCount, countParameters);
                if (!rowsCount.Any())
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Aucune attestation trouvée", instance: HttpContext.Request.Path));

                // Total avant pagination - gérer différents types numériques retournés par Oracle
                var totalValue = rowsCount.FirstOrDefault()?["NB"];
                int total = 0;
                if (totalValue != null)
                {
                    total = Convert.ToInt32(totalValue);
                }

                if (total == 0)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Aucune attestation trouvée", instance: HttpContext.Request.Path));


                var rows = await _oracleService.ExecuteQueryAsync(_sql, parameters);

                // Mapper les résultats (pagination déjà effectuée dans la requête SQL)
                var results = rows.Select(row => new AttestationResponseDto
                {
                    numPolice = row.ContainsKey("NUMEPOLI") ? row["NUMEPOLI"]?.ToString() : null,
                    dateEffet = row.ContainsKey("DATEFFAT") ? (row["DATEFFAT"] as DateTime?) : null,
                    dateEcheance = row.ContainsKey("DATECHAT") ? (row["DATECHAT"] as DateTime?) : null,
                    dateCreation = row.ContainsKey("CREE__LE") ? (row["CREE__LE"] as DateTime?) : null,
                    marqueVehicule = row.ContainsKey("MARQVEHI") ? row["MARQVEHI"]?.ToString() : null,
                    typeVehicule = row.ContainsKey("TYPEVEHI") ? row["TYPEVEHI"]?.ToString() : null,
                    numImmatriculation = row.ContainsKey("NUMEIMMA") ? row["NUMEIMMA"]?.ToString() : null,
                    numChassis = row.ContainsKey("NUMECHAS") ? row["NUMECHAS"]?.ToString() : null,
                    nomAssure = row.ContainsKey("PROPATTE") ? row["PROPATTE"]?.ToString() : null,
                    numAttestation = row.ContainsKey("NUMATTDI") ? row["NUMATTDI"]?.ToString() : null,
                    urlPdf = row.ContainsKey("LIEN_PDF") ? row["LIEN_PDF"]?.ToString() : null,
                    urlQr = row.ContainsKey("LIEN__QR") ? row["LIEN__QR"]?.ToString() : null,
                    urlImage = row.ContainsKey("LIEN_IMG") ? row["LIEN_IMG"]?.ToString() : null,
                    nomIntermediaire = row.ContainsKey("RAISOCIN") ? row["RAISOCIN"].ToString() : null,
                    codeIntermediaire = row.ContainsKey("CODEINTE") ? row["CODEINTE"].ToString() : null,
                    statut = row.ContainsKey("STATUT") ? row["STATUT"].ToString() : null,

                }).ToList();



                return Ok(PaginatedResponse<AttestationResponseDto>.Create(results, total, page, limit));
            }
            catch (OracleNetworkException ex)
            {
                _logger.LogError(ex, "[EndPoint {Route}] Oracle indisponible", _desc_route);
                return StatusCode(503, GeneraleRetour.BuildProblemResponse(
                    new GeneraleRetour
                    {
                        status = 503,
                        detail = "Le service Oracle est temporairement indisponible. Veuillez réessayer dans quelques instants."
                    },
                    instance: HttpContext.Request.Path));
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }

        [Authorize]
        [HttpGet("attestationsOld/{cleRechercheEncode}")]
        public async Task<IActionResult> GetAttestationOld(string cleRechercheEncode, [FromQuery] int page = 1, [FromQuery] int limit = 10, [FromQuery] string status = "", string dateDebut = "", string dateFin = "")
        {
            string _desc_route = "Obtenir une attestation";

            try
            {

                t_user dataUser = GetInfoUser();


                string cleRecherche = WebUtility.UrlDecode(cleRechercheEncode);


                await _traceService.TraceActionAsync(
                  TYPE_ACTION.RECHERCHE_ATTESTATION,
                  userId: dataUser.r_id,
                  userEmail: dataUser.r_email,
                  description: $"Recherche d'attestation : recherche = {cleRecherche}");

                if (string.IsNullOrWhiteSpace(cleRecherche))
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Le numéro de l'attestation est requis", instance: HttpContext.Request.Path));

                // Validation de sécurité pour éviter les injections SQL
                if (!Tools.Tools.IsValidSearchKey(cleRecherche))
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Format de recherche invalide", instance: HttpContext.Request.Path));


                var pagination = new PaginationParams(page, limit);


                string statutSql = "";
                string codeInteSql = "";


                var caracteres = _param_app_settings.immatriculation.charactersToReplace ?? [];

                var numeImmaSql = SqlReplace("a.NUMEIMMA", caracteres);
                var cleRechercheSql = SqlReplace(":cleRecherche", caracteres);

                if (status == "ACTIVE")
                {
                    statutSql = " AND TRUNC(a.DATECHAT) >= TRUNC(SYSDATE)";
                }
                else if (status == "EXPIREE")
                {
                    statutSql = " AND TRUNC(a.DATECHAT) < TRUNC(SYSDATE)";
                }


                if (User.HasScope(Scopes.utilisateur) || User.HasScope(Scopes.responsable_intermediaire)) // Uniquement le site de l'utilisateur connecté
                {
                    codeInteSql = " AND a.CODEINTE =:codeInte";
                }


                // Requête SQL pour compter le nombre total d'attestations correspondant à la recherche
                string _sqlCount = @"SELECT count(*) AS nb
                                        FROM attestation_risque a LEFT JOIN intermediaire i ON a.CODEINTE = i.CODEINTE
                                        WHERE (a.LIEN_PDF IS NOT NULL OR a.LIEN_IMG IS NOT NULL OR a.LIEN__QR IS NOT NULL)
                                          AND ( UPPER(TRIM(a.NUMEIMMA)) = UPPER(:cleRecherche) OR UPPER({numeImmaSql}) = UPPER({cleRechercheSql}) OR UPPER(TRIM(a.NUMECHAS)) = UPPER(:cleRecherche) OR TRIM(a.NUMATTDI) = UPPER(:cleRecherche) OR UPPER(TO_CHAR(a.NUMEPOLI)) = UPPER(:cleRecherche) OR UPPER(TO_CHAR(a.CODEINTE)) || '/' || UPPER(TRIM(TO_CHAR(a.NUMEPOLI))) = UPPER(:cleRecherche))
                                           {statutSql}{codeInteSql}";
                _sqlCount = _sqlCount.Replace("{statutSql}", statutSql);
                _sqlCount = _sqlCount.Replace("{codeInteSql}", codeInteSql);
                _sqlCount = _sqlCount.Replace("{numeImmaSql}", numeImmaSql);
                _sqlCount = _sqlCount.Replace("{cleRechercheSql}", cleRechercheSql);

                // Requête SQL sécurisée avec pagination Oracle (ROWNUM)
                int offset = (page - 1) * limit;
                string _sql = @"SELECT * FROM (
                                    SELECT t.*, ROWNUM rn
                                    FROM (
                                        SELECT TO_CHAR(a.CODEINTE) || '/' || TO_CHAR(a.NUMEPOLI) AS NUMEPOLI,
                                               a.DATEFFAT,a.DATECHAT,a.MARQVEHI,a.TYPEVEHI,a.NUMEIMMA,a.NUMECHAS,
                                               a.PROPATTE,a.NUMATTDI,a.LIEN_PDF,a.LIEN__QR,a.LIEN_IMG,a.CODEINTE,
                                               i.RAISOCIN,a.CREE__LE,
                                         CASE WHEN TRUNC(a.DATECHAT) >= TRUNC(SYSDATE) THEN 'ACTIVE' ELSE 'EXPIREE' END AS STATUT
                                        FROM attestation_risque a 
                                        LEFT JOIN intermediaire i ON a.CODEINTE = i.CODEINTE
                                        WHERE (a.LIEN_PDF IS NOT NULL OR a.LIEN_IMG IS NOT NULL OR a.LIEN__QR IS NOT NULL)
                                          AND (UPPER(TRIM(a.NUMEIMMA)) = UPPER(:cleRecherche) OR UPPER(TRIM(a.NUMECHAS)) = UPPER(:cleRecherche) OR 
                                               UPPER(TRIM(a.NUMATTDI)) = UPPER(:cleRecherche) OR UPPER(TO_CHAR(a.NUMEPOLI)) = :cleRecherche OR
                                               UPPER({numeImmaSql}) = UPPER({cleRechercheSql}) OR
                                               UPPER(TO_CHAR(a.CODEINTE)) || '/' || UPPER(TRIM(TO_CHAR(a.NUMEPOLI))) = UPPER(:cleRecherche))
                                           {statutSql}{codeInteSql}
                                        ORDER BY a.CREE__LE DESC, a.DATECHAT DESC, a.DATEFFAT DESC
                                    ) t
                                    WHERE ROWNUM <= :maxRow
                                )
                                WHERE rn > :offset";

                _sql = _sql.Replace("{statutSql}", statutSql);
                _sql = _sql.Replace("{codeInteSql}", codeInteSql);
                _sql = _sql.Replace("{numeImmaSql}", numeImmaSql);
                _sql = _sql.Replace("{cleRechercheSql}", cleRechercheSql);

                // Paramètres pour la requête COUNT
                var countParameters = new Dictionary<string, object>
                {
                    { ":cleRecherche", cleRecherche }
                };


                // Paramètres pour la requête paginée
                var parameters = new Dictionary<string, object>
                {
                    { ":cleRecherche", cleRecherche },
                    { ":offset", offset },
                    { ":maxRow", offset + limit }
                };

                if (!string.IsNullOrWhiteSpace(codeInteSql))
                {
                    string codeInte = dataUser.r_site != null ? dataUser.r_site.r_code : string.Empty;
                    parameters.Add(":codeInte", codeInte);
                    countParameters.Add(":codeInte", codeInte);
                }


                var rowsCount = await _oracleService.ExecuteQueryAsync(_sqlCount, countParameters);
                if (!rowsCount.Any())
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Aucune attestation trouvée", instance: HttpContext.Request.Path));

                // Total avant pagination - gérer différents types numériques retournés par Oracle
                var totalValue = rowsCount.FirstOrDefault()?["NB"];
                int total = 0;
                if (totalValue != null)
                {
                    total = Convert.ToInt32(totalValue);
                }

                if (total == 0)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Aucune attestation trouvée", instance: HttpContext.Request.Path));


                var rows = await _oracleService.ExecuteQueryAsync(_sql, parameters);

                // Mapper les résultats (pagination déjà effectuée dans la requête SQL)
                var results = rows.Select(row => new AttestationResponseDto
                {
                    numPolice = row.ContainsKey("NUMEPOLI") ? row["NUMEPOLI"]?.ToString() : null,
                    dateEffet = row.ContainsKey("DATEFFAT") ? (row["DATEFFAT"] as DateTime?) : null,
                    dateEcheance = row.ContainsKey("DATECHAT") ? (row["DATECHAT"] as DateTime?) : null,
                    dateCreation = row.ContainsKey("CREE__LE") ? (row["CREE__LE"] as DateTime?) : null,
                    marqueVehicule = row.ContainsKey("MARQVEHI") ? row["MARQVEHI"]?.ToString() : null,
                    typeVehicule = row.ContainsKey("TYPEVEHI") ? row["TYPEVEHI"]?.ToString() : null,
                    numImmatriculation = row.ContainsKey("NUMEIMMA") ? row["NUMEIMMA"]?.ToString() : null,
                    numChassis = row.ContainsKey("NUMECHAS") ? row["NUMECHAS"]?.ToString() : null,
                    nomAssure = row.ContainsKey("PROPATTE") ? row["PROPATTE"]?.ToString() : null,
                    numAttestation = row.ContainsKey("NUMATTDI") ? row["NUMATTDI"]?.ToString() : null,
                    urlPdf = row.ContainsKey("LIEN_PDF") ? row["LIEN_PDF"]?.ToString() : null,
                    urlQr = row.ContainsKey("LIEN__QR") ? row["LIEN__QR"]?.ToString() : null,
                    urlImage = row.ContainsKey("LIEN_IMG") ? row["LIEN_IMG"]?.ToString() : null,
                    nomIntermediaire = row.ContainsKey("RAISOCIN") ? row["RAISOCIN"].ToString() : null,
                    codeIntermediaire = row.ContainsKey("CODEINTE") ? row["CODEINTE"].ToString() : null,
                    statut = row.ContainsKey("STATUT") ? row["STATUT"].ToString() : null,

                }).ToList();



                return Ok(PaginatedResponse<AttestationResponseDto>.Create(results, total, page, limit));
            }
            catch (OracleNetworkException ex)
            {
                _logger.LogError(ex, "[EndPoint {Route}] Oracle indisponible", _desc_route);
                return StatusCode(503, GeneraleRetour.BuildProblemResponse(
                    new GeneraleRetour
                    {
                        status = 503,
                        detail = "Le service Oracle est temporairement indisponible. Veuillez réessayer dans quelques instants."
                    },
                    instance: HttpContext.Request.Path));
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }



        [Authorize]
        [HttpGet("attestations/{numAttestation}/cedeao")]
        public async Task<IActionResult> AttestationCedeao(string numAttestation)
        {
            string _desc_route = "Impression de l'attestation Cedeao";

            try
            {
                if (string.IsNullOrWhiteSpace(numAttestation))
                    return BadRequest(GeneraleRetour.BuildNotFound(detail: "Le numéro de l'attestation est requis", instance: HttpContext.Request.Path));

                await _traceService.TraceActionAsync(TYPE_ACTION.TELECHARGEMENT_CEDEAO, description: $"Impression de l'attestation Cedeao : {numAttestation}");

                var result = await _ServiceAsaci.printCedeao(numAttestation);
                if (result.status != 200)
                {
                    return StatusCode(result.status,
                        GeneraleRetour.BuildProblemResponse(new GeneraleRetour { status = result.status, detail = result.detail }, instance: HttpContext.Request.Path));
                }

                var res_data = JsonConvert.DeserializeObject<dynamic>(result.data);

                // Convertir Base64 en image
                string base64 = res_data.base64?.ToString();

                if (string.IsNullOrWhiteSpace(base64))
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "L'image Base64 est manquante dans la réponse", instance: HttpContext.Request.Path));

                return Ok(new { base64 = base64 });

            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));

            }
        }


        [Authorize]
        [HttpGet("attestations/download/{fileName}")]

        public async Task<IActionResult> DownloadZip(string fileName)
        {
            var path = Path.Combine(Path.GetTempPath(), fileName);
            string _desc_route = "Télécharger le fichier ZIP";

            if (!System.IO.File.Exists(path))
            {
                return NotFound("Fichier introuvable.");
            }


            await _traceService.TraceActionAsync(TYPE_ACTION.TELECHARGEMENT_ZIP, description: $"Téléchargement de l'archive {fileName}");



            //// Supprimer le fichier après téléchargement du client
            //HttpContext.Response.OnCompleted(async () =>
            //{
            //    try
            //    {
            //        if (System.IO.File.Exists(path))
            //        {
            //            System.IO.File.Delete(path);
            //        }
            //    }
            //    catch (Exception ex)
            //    {
            //        _logger.LogError(ex,$"[{_desc_route}]");
            //    }


            //    await Task.CompletedTask;
            //});

            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

            return File(stream, "application/zip", fileName);
        }




        [HttpGet("attestations/zip/sse/{id}")]
        public async Task GetZipSse(string id)
        {

            Response.ContentType = "text/event-stream";
            Response.Headers["Cache-Control"] = "no-cache";
            Response.Headers["X-Accel-Buffering"] = "no";

            var job = _manager.Get(id);


            if (job == null)
            {
                Response.StatusCode = 404;
                return;
            }


            async Task SendEvent(string type, object data)
            {
                var json = JsonConvert.SerializeObject(data);

                await HttpContext.Response.WriteAsync(
                    $"event: {type}\n" +
                    $"data: {json}\n\n"
                );

                await HttpContext.Response.Body.FlushAsync();
            }


            await foreach (var item in job.Events.Reader.ReadAllAsync())
            {

                var json = JsonConvert.SerializeObject(item);
                var eventData = JsonConvert.DeserializeObject<JobEvent>(json);

                await SendEvent(eventData.type, eventData.data);


                if (eventData.type == "complete")
                {
                    // arrêter le SSE
                    break;
                }

            }

            // Supprimer le job après fermeture du SSE
            job.Events.Writer.Complete();

        }

        #endregion
        [Authorize]
        [RequireScope(Scopes.administrateur)]
        [HttpGet("sites")]
        public async Task<IActionResult> ChargerLesSites()
        {
            string _desc_route = "Charger les sites";

            try
            {

                string _sql = @" SELECT CODEINTE, RAISOCIN,CODTYPIN FROM INTERMEDIAIRE";

                var rows = await _oracleService.ExecuteQueryAsync(_sql);

                if (!rows.Any())
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Aucun site trouvé", instance: HttpContext.Request.Path));

                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (row.ContainsKey("RAISOCIN") && row["RAISOCIN"] != null)
                    {

                        string codeInt = row["CODEINTE"]?.ToString();
                        string raisonInt = row["RAISOCIN"]?.ToString();
                        string codeType = row["CODTYPIN"]?.ToString();


                        int typeSiteId = 0;
                        var existingTypeSite = await _dbContext.t_type_site.FirstOrDefaultAsync(s => s.r_code == codeType);
                        if (existingTypeSite != null)
                        {
                            typeSiteId = existingTypeSite.r_id;
                        }


                        var existingSite = await _dbContext.t_site.FirstOrDefaultAsync(s => s.r_code == codeInt);
                        if (existingSite != null)
                        {
                            existingSite.r_nom = raisonInt;
                            existingSite.r_type_site_id_fk = typeSiteId;
                            _dbContext.Update(existingSite);
                            continue;
                        }
                        else
                        {
                            t_site s = new t_site
                            {
                                r_code = codeInt,
                                r_nom = raisonInt,
                                r_type_site_id_fk = typeSiteId

                            };

                            _dbContext.Add(s);
                        }

                    }

                    await _dbContext.SaveChangesAsync();
                }

                return Ok("Opération terminée avec succès");
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }


        [Authorize]
        [RequireScope(Scopes.administrateur)]
        [HttpGet("types-avenant")]
        public async Task<IActionResult> ChargerLesTypesAvenant()
        {
            string _desc_route = "Charger les types d'avenant";

            try
            {

                string _sql = @" SELECT CODTYPAV, LIBTYPAV FROM TYPE_AVENANT";

                var rows = await _oracleService.ExecuteQueryAsync(_sql);

                if (!rows.Any())
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Aucun type d'avenant trouvé", instance: HttpContext.Request.Path));

                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (row.ContainsKey("RAISOCIN") && row["RAISOCIN"] != null)
                    {

                        string codeType = row["CODTYPAV"]?.ToString();
                        string LibType = row["LIBTYPAV"]?.ToString();



                        var existingTypeAvenant = await _dbContext.t_type_avenant.FirstOrDefaultAsync(s => s.r_code_metier == codeType);
                        if (existingTypeAvenant != null)
                        {
                            existingTypeAvenant.r_libelle = LibType;
                            _dbContext.Update(existingTypeAvenant);
                            continue;
                        }
                        else
                        {
                            t_type_avenant s = new t_type_avenant
                            {
                                r_code_metier = codeType,
                                r_libelle = LibType

                            };

                            _dbContext.t_type_avenant.Add(s);
                        }

                    }

                    await _dbContext.SaveChangesAsync();
                }

                return Ok("Opération terminée avec succès");
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }



        [Authorize]
        [RequireScope(Scopes.administrateur)]
        [HttpGet("sites/types")]
        public async Task<IActionResult> ChargerLesTypesDeSites()
        {
            string _desc_route = "Charger les types de sites";

            try
            {

                string _sql = @" SELECT CODTYPIN, LIBTYPIN FROM TYPE_INTERMEDIAIRE";

                var rows = await _oracleService.ExecuteQueryAsync(_sql);

                if (!rows.Any())
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Aucun type de site trouvé", instance: HttpContext.Request.Path));

                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];

                    string codeType = row["CODTYPIN"]?.ToString();
                    string libelleType = row["LIBTYPIN"]?.ToString();

                    if (row.ContainsKey("LIBTYPIN") && libelleType != null)
                    {

                        var existingType = await _dbContext.t_type_site.FirstOrDefaultAsync(t => t.r_code == codeType);
                        if (existingType != null)
                        {
                            existingType.r_libelle = libelleType;
                            _dbContext.Update(existingType);
                            continue;
                        }
                        else
                        {
                            t_type_site s = new t_type_site
                            {
                                r_code = codeType,
                                r_libelle = libelleType
                            };

                            _dbContext.Add(s);
                        }

                    }

                    await _dbContext.SaveChangesAsync();
                }

                return Ok("Opération terminée avec succès");
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }




        [Authorize]
        [HttpGet("demandes/annulations")]
        public async Task<IActionResult> ListDemandeAnnulation([FromQuery] int page = 1, [FromQuery] int limit = 20, [FromQuery] string? type = null, [FromQuery] int? status = null)
        {

            var user = GetInfoUser();
            if (user == null)
                return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));


            var pagination = new PaginationParams(page, limit);

            var query = _dbContext.t_demande_annulation.AsQueryable();

            if (!User.HasScope(Scopes.administrateur))
            {
                if (User.HasScope(Scopes.responsable_reseau))
                {
                    query = query.Where(j => (j.r_user != null && j.r_user.r_type != TYPE_UTILISATEUR.ADMINISTRATEUR) || j.r_user_id_fk == user.r_id);
                }
                else if (User.HasScope(Scopes.bureau_direct) || User.HasScope(Scopes.responsable_intermediaire))
                {
                    query = query.Where(j => (j.r_user != null && j.r_user.r_site_id_fk == user.r_site_id_fk) || j.r_user_id_fk == user.r_id);
                }
                else
                {
                    query = query.Where(j => j.r_user_id_fk == user.r_id);
                }
            }




            // Filtre par statut si fourni (valeurs : RUNNING, COMPLETED, CANCELLED)
            if (status > 0)
            {
                query = query.Where(x => (int)x.r_status == status);
            }


            var total = await query.CountAsync();


            var demandesDto = await query
                .OrderByDescending(x => x.r_created_at)
                .Skip((pagination.page - 1) * pagination.limit)
                .Take(pagination.limit)
                .ProjectTo<demandeAnnulationResponseDto>(_mapper.ConfigurationProvider)
                .ToListAsync();



            return Ok(PaginatedResponse<demandeAnnulationResponseDto>.Create(demandesDto, total, pagination.page, pagination.limit));

        }



        [Authorize]
        [HttpPost("demandes/annulations")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> CreerUneDemandeAnnulation([FromForm] demandeAnnulationCreateFormDto body)
        {
            const string _desc_route = "Créer une demande d'annulation";

            try
            {
                var user = GetInfoUser();
                if (user == null)
                    return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));

                if (body == null)
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Les données sont requises", instance: HttpContext.Request.Path));

                if (body.motifId <= 0)
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Le motif d'annulation est requis", instance: HttpContext.Request.Path));



                var hasReference = !string.IsNullOrWhiteSpace(body.numPolice)
                                   || !string.IsNullOrWhiteSpace(body.numAttestation)
                                   || !string.IsNullOrWhiteSpace(body.numImmatriculation);

                if (!hasReference)
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Au moins une référence est requise (numPolice, numAttestation ou numImmatriculation)", instance: HttpContext.Request.Path));

                int siteId = (int)body.siteId;

                if (string.IsNullOrEmpty(body.siteCode) && (body.siteId == null && siteId == 0))
                    return NotFound(GeneraleRetour.BuildBadRequest(detail: "L'intérmediaire est requis ", instance: HttpContext.Request.Path));

                if (siteId == 0)
                {
                    var site = await _dbContext.t_site
                                       .FirstOrDefaultAsync(m => m.r_code == body.siteCode && m.r_is_delete != true);

                    if (site == null)
                        return NotFound(GeneraleRetour.BuildNotFound(detail: "Intermédiaire / Site introuvable", instance: HttpContext.Request.Path));

                    siteId = site.r_id;
                }


                //  if (body.files == null || !body.files.Any())
                //      return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Au moins un fichier est requis (clé form-data: files)", instance: HttpContext.Request.Path));

                var motif = await _dbContext.t_motif_annulation
                    .FirstOrDefaultAsync(m => m.r_id == body.motifId && m.r_is_delete != true);

                if (motif == null)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Motif d'annulation introuvable", instance: HttpContext.Request.Path));


                // Vérifier si les fichiers necessaires avec le motif sont présents 

                if (motif.r_file_atd_required == true)
                {

                    var fileExists = body.files != null &&
                                     body.files.Any(f => f.typeId.HasValue && f.typeId.Value == (int)TYPE_FICHIER.PREUVE_DEMANDE_ATD);

                    if (!fileExists)
                    {
                        return BadRequest(
                            GeneraleRetour.BuildBadRequest(
                                detail: $"L' attestation digitale est requis pour le motif d'annulation '{motif.r_libelle}'",
                                instance: HttpContext.Request.Path
                            )
                        );
                    }
                }


                if (motif.r_file_carte_grise_required == true)
                {

                    var fileExists = body.files != null &&
                                     body.files.Any(f => f.typeId.HasValue && f.typeId.Value == (int)TYPE_FICHIER.PREUVE_DEMANDE_CARTE_GRISE);

                    if (!fileExists)
                    {
                        return BadRequest(
                            GeneraleRetour.BuildBadRequest(
                                detail: $"La carte grise est requise pour le motif d'annulation '{motif.r_libelle}'",
                                instance: HttpContext.Request.Path
                            )
                        );
                    }
                }


                if (motif.r_file_cpa_required == true)
                {

                    var fileExists = body.files != null &&
                                     body.files.Any(f => f.typeId.HasValue && f.typeId.Value == (int)TYPE_FICHIER.PREUVE_DEMANDE_CPA);

                    if (!fileExists)
                    {
                        return BadRequest(
                            GeneraleRetour.BuildBadRequest(
                                detail: $"Les conditions particulières sont requises pour le motif d'annulation '{motif.r_libelle}'",
                                instance: HttpContext.Request.Path
                            )
                        );
                    }
                }



                if (motif.r_file_other_required == true)
                {

                    var fileExists = body.files != null &&
                                     body.files.Any(f => f.typeId.HasValue && f.typeId.Value == (int)TYPE_FICHIER.PREUVE_DEMANDE_OTHER);

                    if (!fileExists)
                    {
                        return BadRequest(
                            GeneraleRetour.BuildBadRequest(
                                detail: $"D'autres fichiers sont requis pour le motif d'annulation '{motif.r_libelle}'",
                                instance: HttpContext.Request.Path
                            )
                        );
                    }
                }




                var demande = new t_demande_annulation
                {
                    r_status = STATUT_DEMANDE_ANNULATION.EN_ATTENTE,
                    r_user_id_fk = user.r_id,
                    r_site_id_fk = siteId,
                    r_motif_annulation_id_fk = body.motifId,
                    r_num_police = body.numPolice?.Trim(),
                    r_num_attestation = body.numAttestation?.Trim(),
                    r_num_immatriculation = body.numImmatriculation?.Trim(),
                    r_created_by = user.r_id,
                    r_created_at = DateTime.UtcNow
                };

                await _dbContext.t_demande_annulation.AddAsync(demande);
                await _dbContext.SaveChangesAsync();

                demande.r_reference = $"DA-{demande.r_id:D6}";
                _dbContext.t_demande_annulation.Update(demande);
                await _dbContext.SaveChangesAsync();

                var webRoot = GetWebRoot();

                var uploadFolder = Path.Combine(webRoot, "uploads", "demandes-annulations");
                Directory.CreateDirectory(uploadFolder);

                var fichiers = new List<t_demande_annulation_fichier>();


                if (body.files != null && body.files.Count > 0)
                {
                    foreach (var fileCurrent in body.files)
                    {
                        var file = fileCurrent.file;
                        if (file == null || file.Length == 0)
                            continue;

                        // Si le type est envoyé en tant qu'entier (typeId), utiliser sa valeur; sinon fallback
                        TYPE_FICHIER typeFichier;
                        if (fileCurrent.typeId.HasValue && fileCurrent.typeId.Value > 0)
                        {
                            try
                            {
                                typeFichier = (TYPE_FICHIER)fileCurrent.typeId.Value;
                            }
                            catch
                            {
                                typeFichier = TYPE_FICHIER.PREUVE_DEMANDE_OTHER;
                            }
                        }
                        else
                        {
                            typeFichier = TYPE_FICHIER.PREUVE_DEMANDE_OTHER;
                        }

                        var extension = Path.GetExtension(file.FileName);
                        var safeName = $"{Guid.NewGuid():N}{extension}";
                        var filePath = Path.Combine(uploadFolder, safeName);

                        await using var stream = new FileStream(filePath, FileMode.Create);
                        await file.CopyToAsync(stream);

                        fichiers.Add(new t_demande_annulation_fichier
                        {
                            r_demande_annulation_id_fk = demande.r_id,
                            r_nom_fichier = file.FileName,
                            r_nom_fichier_save = safeName,
                            r_type = typeFichier,
                            r_created_by = user.r_id,
                            r_created_at = DateTime.UtcNow
                        });
                    }
                }





                if (fichiers.Count > 0)
                {
                    await _dbContext.t_demande_annulation_fichier.AddRangeAsync(fichiers);
                    await _dbContext.SaveChangesAsync();
                }

                var createdDto = await _dbContext.t_demande_annulation
                    .Where(d => d.r_id == demande.r_id)
                    .ProjectTo<demandeAnnulationResponseDto>(_mapper.ConfigurationProvider)
                    .FirstOrDefaultAsync();


                return Ok(createdDto);
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }


        [Authorize]
        [RequireAnyScope(Scopes.administrateur, Scopes.responsable_reseau, Scopes.responsable_intermediaire)]

        [HttpPut("demandes/annulations/{id}/rejets")]
        public async Task<IActionResult> RejeterUneDemandeAnnulation(int id, [FromBody] demandeAnnulationRejetDto body)
        {
            const string _desc_route = "Réjeter une demande d'annulation";

            try
            {
                var user = GetInfoUser();
                if (user == null)
                    return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));

                if (body == null)
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Les données sont requises", instance: HttpContext.Request.Path));

                if (string.IsNullOrWhiteSpace(body.motifRejet))
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Le motif de rejet est requis", instance: HttpContext.Request.Path));


                var demande = await _dbContext.t_demande_annulation
                    .FirstOrDefaultAsync(m => m.r_id == id && m.r_is_delete != true);

                if (demande.r_status == STATUT_DEMANDE_ANNULATION.REJETE)
                    return BadRequest(GeneraleRetour.BuildConflict(detail: "La demande d'annulation a déjà été rejetée", instance: HttpContext.Request.Path));

                if (demande.r_status == STATUT_DEMANDE_ANNULATION.TRAITE)
                    return BadRequest(GeneraleRetour.BuildConflict(detail: "La demande d'annulation a déjà été traitée", instance: HttpContext.Request.Path));

                if (demande == null)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "La demande d'annulation est introuvable", instance: HttpContext.Request.Path));

                demande.r_motif_rejet = body.motifRejet;
                demande.r_date_traitement = DateTime.UtcNow;
                demande.r_user_traite_id_fk = user.r_id;
                demande.r_status = STATUT_DEMANDE_ANNULATION.REJETE;

                _dbContext.t_demande_annulation.Update(demande);
                await _dbContext.SaveChangesAsync();

                var updatedDto = await _dbContext.t_demande_annulation
                    .Where(d => d.r_id == demande.r_id)
                    .ProjectTo<demandeAnnulationResponseDto>(_mapper.ConfigurationProvider)
                    .FirstOrDefaultAsync();

                return Ok(updatedDto);
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }



        [Authorize]
        [RequireAnyScope(Scopes.administrateur, Scopes.responsable_reseau, Scopes.responsable_intermediaire)]
        [HttpPut("demandes/annulations/{id}/traitements")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> TraiterUneDemandeAnnulation(int id, [FromForm] List<IFormFile>? files)
        {
            const string _desc_route = "Valider une demande d'annulation";

            try
            {
                var user = GetInfoUser();
                if (user == null)
                    return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));

                var demande = await _dbContext.t_demande_annulation
                    .FirstOrDefaultAsync(m => m.r_id == id && m.r_is_delete != true);

                if (demande == null)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "La demande d'annulation est introuvable", instance: HttpContext.Request.Path));

                if (demande.r_status == STATUT_DEMANDE_ANNULATION.REJETE)
                    return BadRequest(GeneraleRetour.BuildConflict(detail: "La demande d'annulation a déjà été rejetée", instance: HttpContext.Request.Path));

                if (demande.r_status == STATUT_DEMANDE_ANNULATION.TRAITE)
                    return BadRequest(GeneraleRetour.BuildConflict(detail: "La demande d'annulation a déjà été traitée", instance: HttpContext.Request.Path));

                demande.r_status = STATUT_DEMANDE_ANNULATION.TRAITE;
                demande.r_date_traitement = DateTime.UtcNow;
                demande.r_user_traite_id_fk = user.r_id;

                _dbContext.t_demande_annulation.Update(demande);
                await _dbContext.SaveChangesAsync();

                var preuves = new List<t_demande_annulation_fichier>();
                if (files != null && files.Any(f => f != null && f.Length > 0))
                {
                    var webRoot = GetWebRoot();
                    var uploadFolder = Path.Combine(webRoot, "uploads", "demandes-annulations");
                    Directory.CreateDirectory(uploadFolder);

                    foreach (var file in files.Where(f => f != null && f.Length > 0))
                    {
                        var extension = Path.GetExtension(file.FileName);
                        var safeName = $"{Guid.NewGuid():N}{extension}";
                        var filePath = Path.Combine(uploadFolder, safeName);

                        await using var stream = new FileStream(filePath, FileMode.Create);
                        await file.CopyToAsync(stream);

                        preuves.Add(new t_demande_annulation_fichier
                        {
                            r_demande_annulation_id_fk = demande.r_id,
                            r_nom_fichier = file.FileName,
                            r_nom_fichier_save = safeName,
                            r_type = TYPE_FICHIER.PREUVE_TRAITEMENT,
                            r_created_by = user.r_id,
                            r_created_at = DateTime.UtcNow
                        });
                    }
                }

                if (preuves.Count > 0)
                {
                    await _dbContext.t_demande_annulation_fichier.AddRangeAsync(preuves);
                    await _dbContext.SaveChangesAsync();
                }

                var updatedDto = await _dbContext.t_demande_annulation
                     .Where(d => d.r_id == demande.r_id)
                    .ProjectTo<demandeAnnulationResponseDto>(_mapper.ConfigurationProvider)
                    .FirstOrDefaultAsync();

                return Ok(updatedDto);
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }


        [Authorize]
        [RequireAnyScope(Scopes.administrateur, Scopes.responsable_reseau, Scopes.responsable_intermediaire)]
        [HttpPut("demandes/annulations/{id}/validations")]
        public async Task<IActionResult> ValiderUneDemandeAnnulation(int id)
        {
            const string _desc_route = "Valider une demande d'annulation";

            try
            {
                var user = GetInfoUser();
                if (user == null)
                    return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));

                var demande = await _dbContext.t_demande_annulation
                    .FirstOrDefaultAsync(m => m.r_id == id && m.r_is_delete != true);

                if (demande == null)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "La demande d'annulation est introuvable", instance: HttpContext.Request.Path));

                if (demande.r_status != STATUT_DEMANDE_ANNULATION.EN_ATTENTE)
                    return BadRequest(GeneraleRetour.BuildConflict(detail: "La demande d'annulation n'est pas en attente", instance: HttpContext.Request.Path));


                demande.r_status = STATUT_DEMANDE_ANNULATION.VALIDE;
                demande.r_date_validation = DateTime.UtcNow;
                demande.r_user_valideur_id_fk = user.r_id;

                _dbContext.t_demande_annulation.Update(demande);
                await _dbContext.SaveChangesAsync();


                var updatedDto = await _dbContext.t_demande_annulation
                    .Where(d => d.r_id == demande.r_id)
                    .ProjectTo<demandeAnnulationResponseDto>(_mapper.ConfigurationProvider)
                    .FirstOrDefaultAsync();

                return Ok(updatedDto);
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }



        [Authorize]
        [HttpGet("demandes/annulations/{id}")]
        public async Task<IActionResult> GetDemandeAnnulation(int id)
        {
            const string _desc_route = "Détails d'une demande d'annulation";

            try
            {
                var user = GetInfoUser();
                if (user == null)
                    return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));


                var demandeDto = await _dbContext.t_demande_annulation
                                        .Where(m => m.r_id == id && m.r_is_delete != true)
                                          .ProjectTo<demandeAnnulationResponseDto>(_mapper.ConfigurationProvider)
                                          .FirstOrDefaultAsync();



                return Ok(demandeDto);

            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }

        [Authorize]
        [HttpGet("demandes/annulations/{id}/pdf")]
        public async Task<IActionResult> GenererEtatDemandeAnnulation(int id)
        {
            const string _desc_route = "Générer la fiche PDF d'une demande d'annulation";

            try
            {
                var user = GetInfoUser();
                if (user == null)
                    return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));

                var demande = await _dbContext.t_demande_annulation
                    .Include(d => d.r_user)
                    .Include(d => d.r_user_traite)
                    .Include(d => d.r_site)
                    .Include(d => d.r_motif_annulation)
                    .FirstOrDefaultAsync(m => m.r_id == id && m.r_is_delete != true);

                if (demande == null)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "La demande d'annulation est introuvable", instance: HttpContext.Request.Path));

                Settings.License = LicenseType.Community;

                var nomComplet = $"{demande.r_user?.r_nom} {demande.r_user?.r_prenom}".Trim();
                if (string.IsNullOrWhiteSpace(nomComplet))
                    nomComplet = "-";

                var reference = string.IsNullOrWhiteSpace(demande.r_reference)
                    ? $"-"
                    : demande.r_reference;

                var statusLibelle = demande.r_status switch
                {
                    STATUT_DEMANDE_ANNULATION.EN_ATTENTE => "EN ATTENTE",
                    STATUT_DEMANDE_ANNULATION.TRAITE => "TRAITÉE",
                    STATUT_DEMANDE_ANNULATION.REJETE => "REJETÉE",
                    _ => "-"
                };

                var statusColor = demande.r_status switch
                {
                    STATUT_DEMANDE_ANNULATION.EN_ATTENTE => QuestPDF.Helpers.Colors.Orange.Darken1,
                    STATUT_DEMANDE_ANNULATION.TRAITE => QuestPDF.Helpers.Colors.Green.Darken2,
                    STATUT_DEMANDE_ANNULATION.REJETE => QuestPDF.Helpers.Colors.Red.Darken2,
                    _ => QuestPDF.Helpers.Colors.Grey.Darken1
                };

                var statusBackground = demande.r_status switch
                {
                    STATUT_DEMANDE_ANNULATION.EN_ATTENTE => QuestPDF.Helpers.Colors.Orange.Lighten5,
                    STATUT_DEMANDE_ANNULATION.TRAITE => QuestPDF.Helpers.Colors.Green.Lighten5,
                    STATUT_DEMANDE_ANNULATION.REJETE => QuestPDF.Helpers.Colors.Red.Lighten5,
                    _ => QuestPDF.Helpers.Colors.Grey.Lighten4
                };

                var dateEdition = DateTime.Now;
                var dateCreation = demande.r_created_at?.ToLocalTime().ToString("dd/MM/yyyy");
                var dateTraitement = demande.r_date_traitement?.ToLocalTime().ToString("dd/MM/yyyy");
                var nomEditeur = $"{user.r_nom} {user.r_prenom}".Trim();
                if (string.IsNullOrWhiteSpace(nomEditeur))
                    nomEditeur = "Utilisateur inconnu";

                var personneTraitement = $"{demande.r_user_traite?.r_nom} {demande.r_user_traite?.r_prenom}".Trim();




                byte[]? logoBytes = null;
                var logoPaths = new[]
                {
                    Path.Combine(_env.ContentRootPath, "assets", "logo.png"),
                    Path.Combine(_env.ContentRootPath, "assets", "images", "logo.png"),
                    Path.Combine(GetWebRoot(), "assets", "logo.png"),
                    Path.Combine(GetWebRoot(), "assets", "images", "logo.png")
                };

                var logoPath = logoPaths.FirstOrDefault(System.IO.File.Exists);
                if (!string.IsNullOrWhiteSpace(logoPath))
                    logoBytes = await System.IO.File.ReadAllBytesAsync(logoPath);

                var pdfBytes = Document.Create(container =>
                {
                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4);
                        page.Margin(30);
                        page.DefaultTextStyle(x => x.FontSize(11).FontColor(QuestPDF.Helpers.Colors.Grey.Darken3));

                        page.Footer().PaddingTop(6).Column(footer =>
                        {
                            footer.Item().LineHorizontal(1).LineColor(QuestPDF.Helpers.Colors.Grey.Lighten2);
                            footer.Item().PaddingTop(4).Row(row =>
                            {
                                row.RelativeItem().AlignRight().Text($"Édité par {nomEditeur} le {dateEdition:dd/MM/yyyy HH:mm}").FontSize(9).SemiBold().FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                            });
                        });

                        page.Content().Column(column =>
                        {
                            column.Spacing(16);

                            column.Item().Row(row =>
                            {
                                row.ConstantItem(90).Height(60).AlignLeft().AlignMiddle().Element(c =>
                                {
                                    if (logoBytes != null)
                                        c.Image(logoBytes).FitArea();
                                    else
                                        c.Text("ATLANTIQUE\nASSURANCES").FontSize(8).SemiBold().FontColor(QuestPDF.Helpers.Colors.Black);
                                    return c;
                                });

                                row.RelativeItem().Column(left =>
                                {
                                    left.Spacing(4);
                                    left.Item().Text("DEMANDE D'ANNULATION D'ATTESTATION").Bold().FontSize(19).FontColor(QuestPDF.Helpers.Colors.Black);
                                    left.Item().Text($"Demande n° : #{reference}").SemiBold().FontSize(10).FontColor(QuestPDF.Helpers.Colors.Grey.Darken2);
                                });

                                if (demande.r_status != STATUT_DEMANDE_ANNULATION.EN_ATTENTE)
                                {
                                    row.ConstantItem(120).AlignRight().AlignMiddle().Background(statusBackground)
                                                                   .BorderLeft(3).BorderColor(statusColor)
                                                                   .PaddingVertical(8).PaddingHorizontal(10)
                                                                   .AlignCenter()
                                                                   .Text(statusLibelle).Bold().FontSize(12).FontColor(statusColor);
                                }

                            });

                            column.Item().LineHorizontal(2).LineColor(QuestPDF.Helpers.Colors.Black);

                            column.Item().Background(QuestPDF.Helpers.Colors.White).Border(1).BorderColor(QuestPDF.Helpers.Colors.Black).Padding(10).Column(block =>
                            {
                                block.Spacing(2);
                                block.Item().Row(header =>
                                {
                                    header.ConstantItem(4).Background(QuestPDF.Helpers.Colors.Black);
                                    header.RelativeItem().PaddingLeft(8).Text("DÉTAILS DE LA DEMANDE").Bold().FontSize(12).FontColor(QuestPDF.Helpers.Colors.Black);
                                });
                            });

                            column.Item().Border(1).BorderColor(QuestPDF.Helpers.Colors.Black).Padding(8).Column(block =>
                            {
                                block.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn();
                                        columns.RelativeColumn();
                                    });

                                    void AddInfoCell(string label, string? value)
                                    {
                                        table.Cell().PaddingBottom(10).PaddingRight(10).Column(info =>
                                        {
                                            info.Item().Text(label).SemiBold().FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                                            info.Item().PaddingTop(2).Text(string.IsNullOrWhiteSpace(value) ? "-" : value).Bold().FontSize(12).FontColor(QuestPDF.Helpers.Colors.Grey.Darken4);
                                            info.Item().PaddingTop(3).LineHorizontal(0.5f).LineColor(QuestPDF.Helpers.Colors.Grey.Lighten3);
                                        });
                                    }

                                    table.Cell().ColumnSpan(2).PaddingBottom(10).Element(container =>
                                    {
                                        container.Table(innerTable =>
                                        {
                                            innerTable.ColumnsDefinition(columns =>
                                            {
                                                columns.RelativeColumn();
                                                columns.RelativeColumn();
                                                columns.RelativeColumn();
                                            });

                                            void AddTopCell(string label, string? value)
                                            {
                                                innerTable.Cell().PaddingRight(8).Column(info =>
                                                {
                                                    info.Item().Text(label).SemiBold().FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                                                    info.Item().PaddingTop(2).Text(string.IsNullOrWhiteSpace(value) ? "-" : value).Bold().FontSize(12).FontColor(QuestPDF.Helpers.Colors.Grey.Darken4);
                                                    info.Item().PaddingTop(3).LineHorizontal(0.5f).LineColor(QuestPDF.Helpers.Colors.Grey.Lighten3);
                                                });
                                            }

                                            AddTopCell("NUMÉRO D'ATTESTATION", demande.r_num_attestation);
                                            AddTopCell("NUMÉRO DE POLICE", demande.r_num_police);
                                            AddTopCell("NUMÉRO D'IMMATRICULATION", demande.r_num_immatriculation);
                                        });

                                        return container;
                                    });


                                    table.Cell().ColumnSpan(2).PaddingBottom(10).Column(info =>
                                    {
                                        info.Item().Text("AGENCE/INTERMEDIAIRE").SemiBold().FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                                        info.Item().PaddingTop(2).Text((demande.r_site?.r_code + " - " + demande.r_site?.r_nom)).Bold().FontSize(12).FontColor(QuestPDF.Helpers.Colors.Grey.Darken4);
                                        info.Item().PaddingTop(3).LineHorizontal(0.5f).LineColor(QuestPDF.Helpers.Colors.Grey.Lighten3);
                                    });

                                    table.Cell().ColumnSpan(2).PaddingBottom(10).Column(info =>
                                    {
                                        info.Item().Text("MOTIF D'ANNULATION").SemiBold().FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                                        info.Item().PaddingTop(2).Text(string.IsNullOrWhiteSpace(demande.r_motif_annulation?.r_libelle) ? "-" : demande.r_motif_annulation?.r_libelle).Bold().FontSize(12).FontColor(QuestPDF.Helpers.Colors.Grey.Darken4);
                                        info.Item().PaddingTop(3).LineHorizontal(0.5f).LineColor(QuestPDF.Helpers.Colors.Grey.Lighten3);
                                    });

                                    AddInfoCell("IDENTITÉ DU DEMANDEUR", nomComplet);
                                    AddInfoCell("DATE DE LA DEMANDE", dateCreation);


                                });
                            });



                            if (demande.r_status != STATUT_DEMANDE_ANNULATION.EN_ATTENTE)
                            {



                                column.Item().Background(QuestPDF.Helpers.Colors.White).Border(1).BorderColor(QuestPDF.Helpers.Colors.Black).Padding(10).Column(block =>
                                {
                                    block.Spacing(2);
                                    block.Item().Row(header =>
                                    {
                                        header.ConstantItem(4).Background(QuestPDF.Helpers.Colors.Black);
                                        header.RelativeItem().PaddingLeft(8).Text("TRAITEMENT DE LA DEMANDE").Bold().FontSize(12).FontColor(QuestPDF.Helpers.Colors.Black);
                                    });
                                });

                                column.Item().Border(1).BorderColor(QuestPDF.Helpers.Colors.Black).Padding(14).Column(block =>
                                {
                                    block.Item().Table(table =>
                                    {
                                        table.ColumnsDefinition(columns =>
                                        {
                                            columns.RelativeColumn();
                                            columns.RelativeColumn();
                                        });

                                        void AddTraitementCell(string label, string? value, string? colorHex = null)
                                        {
                                            table.Cell().PaddingBottom(10).PaddingRight(10).Column(info =>
                                            {
                                                info.Item().Text(label).SemiBold().FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                                                var textEl = info.Item().PaddingTop(2).Text(string.IsNullOrWhiteSpace(value) ? "-" : value).Bold().FontSize(12);
                                                textEl.FontColor(colorHex ?? QuestPDF.Helpers.Colors.Grey.Darken4);
                                                info.Item().PaddingTop(3).LineHorizontal(0.5f).LineColor(QuestPDF.Helpers.Colors.Grey.Lighten3);
                                            });
                                        }

                                        AddTraitementCell("DATE DE TRAITEMENT", dateTraitement);
                                        AddTraitementCell("STATUT FINAL", statusLibelle, statusColor);

                                        table.Cell().ColumnSpan(2).PaddingBottom(10).Column(info =>
                                        {
                                            info.Item().Text("PERSONNE QUI A TRAITÉ").SemiBold().FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                                            info.Item().PaddingTop(2).Text(string.IsNullOrWhiteSpace(personneTraitement) ? "-" : personneTraitement).Bold().FontSize(12).FontColor(QuestPDF.Helpers.Colors.Grey.Darken4);
                                            info.Item().PaddingTop(3).LineHorizontal(0.5f).LineColor(QuestPDF.Helpers.Colors.Grey.Lighten3);
                                        });

                                        if (demande.r_status == STATUT_DEMANDE_ANNULATION.REJETE)
                                        {
                                            table.Cell().ColumnSpan(2).PaddingBottom(10).Column(info =>
                                            {
                                                info.Item().Text("MOTIF DE REJET").SemiBold().FontSize(9).FontColor(QuestPDF.Helpers.Colors.Grey.Darken1);
                                                info.Item().PaddingTop(2).Text(string.IsNullOrWhiteSpace(demande.r_motif_rejet) ? "-" : demande.r_motif_rejet).Bold().FontSize(12).FontColor(QuestPDF.Helpers.Colors.Grey.Darken4);
                                                info.Item().PaddingTop(3).LineHorizontal(0.5f).LineColor(QuestPDF.Helpers.Colors.Grey.Lighten3);
                                            });
                                        }




                                    });
                                });
                            }

                            column.Item().PaddingTop(20).Row(row =>
                            {
                                void AddSignatureBox(string label)
                                {
                                    row.RelativeItem().Border(1).BorderColor(QuestPDF.Helpers.Colors.Grey.Lighten2).Height(120).Column(c =>
                                    {
                                        c.Item().Background(QuestPDF.Helpers.Colors.Grey.Lighten5).Padding(6).AlignCenter().Text(label).SemiBold().FontSize(9).FontColor(QuestPDF.Helpers.Colors.Black);
                                        c.Item().Background(QuestPDF.Helpers.Colors.Grey.Lighten5).Padding(1).AlignCenter().Text("Nom & Prénom(s) & Date & Signature").SemiBold().FontSize(5).FontColor(QuestPDF.Helpers.Colors.Grey.Medium);
                                        c.Item().Extend();
                                    });
                                }

                                AddSignatureBox("Direction de Développement Commercial");
                                row.ConstantItem(12);
                                AddSignatureBox("Direction Technique");
                                row.ConstantItem(12);
                                AddSignatureBox("Direction Risques, Conformité & Contrôle Permanent");
                            });
                        });
                    });
                }).GeneratePdf();

                var fileName = $"fiche-annulation-{reference}.pdf";

                await _traceService.TraceActionAsync(TYPE_ACTION.TELECHARGEMENT_FICHIER, description: $"Génération fiche PDF demande annulation #{demande.r_id}");

                return File(pdfBytes, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }

        [Authorize]
        [HttpGet("demandes/annulations/fichiers/{*fileName}")]
        public async Task<IActionResult> DownloadFichier(string fileName)
        {
            string _desc_route = "Télécharger un fichier";

            if (string.IsNullOrWhiteSpace(fileName))
                return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Nom du fichier manquant", instance: HttpContext.Request.Path));

            var cleaned = fileName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            var baseFolder = Path.Combine(GetWebRoot(), "uploads", "demandes-annulations");
            var fullBase = Path.GetFullPath(baseFolder);
            var path = Path.GetFullPath(Path.Combine(fullBase, cleaned));

            if (!path.StartsWith(fullBase, StringComparison.OrdinalIgnoreCase))
                return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Chemin de fichier invalide", instance: HttpContext.Request.Path));

            if (!System.IO.File.Exists(path))
                return NotFound(GeneraleRetour.BuildNotFound(detail: "Fichier introuvable", instance: HttpContext.Request.Path));

            await _traceService.TraceActionAsync(TYPE_ACTION.TELECHARGEMENT_FICHIER, description: $"Téléchargement du fichier {fileName}");

            var provider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
            if (!provider.TryGetContentType(path, out var contentType))
                contentType = "application/octet-stream";

            var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return File(stream, contentType, Path.GetFileName(path));
        }



        /// GENERATION D'ATTESTATION


        [Authorize]
        [HttpGet("polices")]
        public async Task<IActionResult> GetPolices([FromQuery] long? numPolice, [FromQuery] string? codeIntermediaire, [FromQuery] int page = 1, [FromQuery] int limit = 100, [FromQuery] DateTime? dateDebut = null, [FromQuery] DateTime? dateFin = null)
        {

            string descRoute = $"Liste des polices (page {page}, limit {limit})";

            try
            {
                t_user dataUser = GetInfoUser();




                // Validation pagination
                if (page < 1) page = 1;
                if (limit < 1) limit = 100;

                descRoute = $"Liste des polices (page {page}, limit {limit})";

                await _traceService.TraceActionAsync(TYPE_ACTION.CONSULTER_LISTE_POLICE, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Consulter la liste des polices");


                int offset = (page - 1) * limit;
                int maxRow = offset + limit;

                // Restriction selon les habilitations
                if (User.HasScope(Scopes.utilisateur) ||
                    User.HasScope(Scopes.responsable_intermediaire) ||
                    User.HasScope(Scopes.bureau_direct))
                {
                    codeIntermediaire = dataUser.r_site?.r_code;

                    if (string.IsNullOrWhiteSpace(codeIntermediaire))
                        return Forbid();
                }

                // Construction des conditions
                string whereSql = " WHERE q.CODECATE LIKE '4%' AND q.CODTYPQU = 'C' AND q.NUMEQUIT > 0  ";

                var parameters = new Dictionary<string, object>();

                if (numPolice.HasValue)
                {
                    whereSql += " AND q.NUMEPOLI = :numPolice";
                    parameters.Add(":numPolice", numPolice.Value);
                }

                if (!string.IsNullOrWhiteSpace(codeIntermediaire))
                {
                    whereSql += " AND q.CODEINTE = :codeIntermediaire";
                    parameters.Add(":codeIntermediaire", codeIntermediaire);
                }


                if (dateDebut.HasValue)
                {
                    whereSql += " AND q.CREE__LE >= :dateDebut";
                    parameters.Add(":dateDebut", dateDebut.Value.Date);
                }

                if (dateFin.HasValue)
                {
                    whereSql += " AND q.CREE__LE < :dateFin";
                    parameters.Add(":dateFin", dateFin.Value.Date.AddDays(1));
                }

                if (dateDebut.HasValue && dateFin.HasValue &&
                    dateDebut.Value.Date > dateFin.Value.Date)
                {
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "La date de début ne peut pas être supérieure à la date de fin.", instance: HttpContext.Request.Path));
                }


                // Requête de comptage
                string sqlCount = @"
            SELECT COUNT(*) AS NB
            FROM QUITTANCE q
            LEFT JOIN ASSURE a
ON q.CODEASSU = a.CODEASSU
            " + whereSql;

                // Requête paginée Oracle
                string sql = @"
            SELECT *
            FROM (
                SELECT t.*, ROWNUM rn
                FROM (
                    SELECT
     q.CODEINTE,
     q.NUMEPOLI,
     q.NUMEAVEN,
     q.CODECATE,
     q.DATEEFFE,
     q.DATEECHE,
     a.ADRASSAR,
     q.PRIMNETT,
     q.PRIMTOTA,
     q.NUMEQUIT,
     TRIM(a.RAISSOCI || ' ' || a.PRENASSU) AS ""NOM_SOUSCRIPTEUR"",
     q.CREE__LE,
     i.RAISOCIN
 FROM QUITTANCE q
 LEFT JOIN ASSURE a
     ON q.CODEASSU = a.CODEASSU
 LEFT JOIN INTERMEDIAIRE i
     ON q.CODEINTE = i.CODEINTE
                    " + whereSql + @"
                   ORDER BY q.CREE__LE DESC NULLS LAST, q.NUMEPOLI DESC
                ) t
                WHERE ROWNUM <= :maxRow
            )
            WHERE rn > :offset";

                // Paramètres COUNT
                var countParameters = new Dictionary<string, object>(parameters);

                // Paramètres pagination
                var queryParameters = new Dictionary<string, object>(parameters)
        {
            { ":offset", offset },
            { ":maxRow", maxRow }
        };

                // Exécution COUNT
                var rowsCount = await _oracleService.ExecuteQueryAsync(
                    sqlCount,
                    countParameters
                );

                int total = 0;

                if (rowsCount.Any())
                {
                    var totalValue = rowsCount.FirstOrDefault()?["NB"];

                    if (totalValue != null)
                        total = Convert.ToInt32(totalValue);
                }

                if (total == 0)
                {
                    return NotFound(new
                    {
                        message = "Aucune police trouvée."
                    });
                }

                // Exécution requête paginée
                var rows = await _oracleService.ExecuteQueryAsync(
                    sql,
                    queryParameters
                );

                // Mapping DTO
                var results = rows.Select(row => new PoliceResponseDto
                {
                    numPolice = row.ContainsKey("NUMEPOLI") ? row["NUMEPOLI"]?.ToString() : null,
                    dateEffet = row.ContainsKey("DATEEFFE") ? row["DATEEFFE"] as DateTime? : null,
                    dateEcheance = row.ContainsKey("DATEECHE") ? row["DATEECHE"] as DateTime? : null,
                    dateCreation = row.ContainsKey("CREE__LE") ? row["CREE__LE"] as DateTime? : null,
                    numQuittance = row.ContainsKey("NUMEQUIT") ? row["NUMEQUIT"]?.ToString() : null,
                    primeNette = row.ContainsKey("PRIMNETT") && row["PRIMNETT"] != null ? Convert.ToDecimal(row["PRIMNETT"]) : null,
                    primeTotale = row.ContainsKey("PRIMTOTA") && row["PRIMTOTA"] != null ? Convert.ToDecimal(row["PRIMTOTA"]) : null,
                    nomAssure = row.ContainsKey("NOM_SOUSCRIPTEUR") ? row["NOM_SOUSCRIPTEUR"]?.ToString() : null,
                    numAvenant = row.ContainsKey("NUMEAVEN") ? row["NUMEAVEN"]?.ToString() : null,
                    nomIntermediaire = row.ContainsKey("RAISOCIN") ? row["RAISOCIN"]?.ToString() : null,
                    codeIntermediaire = row.ContainsKey("CODEINTE") ? row["CODEINTE"]?.ToString() : null

                }).ToList();

                return Ok(
                    PaginatedResponse<PoliceResponseDto>.Create(
                        results,
                        total,
                        page,
                        limit
                    )
                );
            }
            catch (OracleNetworkException ex)
            {
                _logger.LogError(ex, "[EndPoint {Route}] Oracle indisponible", descRoute);
                return StatusCode(503, GeneraleRetour.BuildProblemResponse(
                    new GeneraleRetour
                    {
                        status = 503,
                        detail = "Le service est temporairement indisponible. Veuillez réessayer dans quelques instants."
                    },
                    instance: HttpContext.Request.Path));

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[EndPoint {Route}] Erreur lors de la récupération des polices.", descRoute);
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(detail: "Une erreur est survenue lors de la récupération des polices.", instance: HttpContext.Request.Path));

            }
        }




        [Authorize]
        [HttpGet("polices/{numQuittance}")]
        public async Task<IActionResult> GetDetailQuittance([FromRoute] string numQuittance)
        {

            string descRoute = $"Détail de la police";
            try
            {
                t_user dataUser = GetInfoUser();

                await _traceService.TraceActionAsync(TYPE_ACTION.CONSULTER_DETAIL_POLICE, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Consulter le détail de la police : {numQuittance}");


                if (string.IsNullOrWhiteSpace(numQuittance))
                {
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Le numéro de quittance est obligatoire.", instance: HttpContext.Request.Path));
                }


                // ==========================================
                // 1. RECHERCHE DES INFORMATIONS DE QUITTANCE
                // ==========================================
                string sql = @"
            SELECT
                q.NUMEQUIT,
                q.NUMEPOLI,
                q.CODEINTE,
                q.NUMEAVEN,
                q.PRIMNETT,
                q.PRIMTOTA,
                q.CREE__LE,
                q.CODECATE,
                q.DATEEFFE,
                q.DATEECHE,
                a.CODEASSU,
                a.ADRASSAR,
                TRIM(a.RAISSOCI || ' ' || a.PRENASSU) AS ""NOM_SOUSCRIPTEUR"",
                i.RAISOCIN
            FROM QUITTANCE q
          
            LEFT JOIN ASSURE a
                ON q.CODEASSU = a.CODEASSU
            LEFT JOIN INTERMEDIAIRE i
                ON q.CODEINTE = i.CODEINTE
            WHERE q.CODTYPQU = 'C' AND q.NUMEQUIT = :numQuittance";

                var parameters = new Dictionary<string, object>
        {
            { ":numQuittance", numQuittance.Trim() }
        };

                // Restriction selon les habilitations
                if (User.HasScope(Scopes.utilisateur) ||
                    User.HasScope(Scopes.responsable_intermediaire) ||
                    User.HasScope(Scopes.bureau_direct))
                {
                    string codeInte = dataUser.r_site?.r_code;

                    if (string.IsNullOrWhiteSpace(codeInte))
                        return Forbid();

                    sql += " AND q.CODEINTE = :codeIntermediaire";

                    parameters.Add(":codeIntermediaire", codeInte);
                }

                var rows = await _oracleService.ExecuteQueryAsync(
                    sql, parameters);

                if (rows == null || !rows.Any())
                {
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "La police est introuvable dans le système métier", instance: HttpContext.Request.Path));
                }

                var row = rows.First();

                if (row.ContainsKey("NUMEQUIT") &&
                    int.TryParse(row["NUMEQUIT"]?.ToString(), out int numEquit) &&
                    numEquit < 0)
                {
                    return Conflict(GeneraleRetour.BuildConflict(
                        detail: "La police n'est pas encore validée, veuillez la valider dans l'outil métier.",
                        instance: HttpContext.Request.Path
                    ));
                }



                var result = new PoliceResponseDto
                {
                    numPolice = row["NUMEPOLI"]?.ToString(),
                    numQuittance = row["NUMEQUIT"]?.ToString(),
                    numAvenant = row["NUMEAVEN"]?.ToString(),

                    codeIntermediaire = row["CODEINTE"]?.ToString(),
                    nomIntermediaire = row["RAISOCIN"]?.ToString(),

                    dateEffet = row["DATEEFFE"] == null ||
                                row["DATEEFFE"] == DBNull.Value
                        ? null : Convert.ToDateTime(row["DATEEFFE"]),

                    dateEcheance = row["DATEECHE"] == null ||
                                   row["DATEECHE"] == DBNull.Value
                        ? null : Convert.ToDateTime(row["DATEECHE"]),

                    dateCreation = row["CREE__LE"] == null ||
                                   row["CREE__LE"] == DBNull.Value
                        ? null : Convert.ToDateTime(row["CREE__LE"]),

                    primeNette = row["PRIMNETT"] == null ||
                                 row["PRIMNETT"] == DBNull.Value
                        ? null : Convert.ToDecimal(row["PRIMNETT"]),

                    primeTotale = row["PRIMTOTA"] == null ||
                                  row["PRIMTOTA"] == DBNull.Value
                        ? null : Convert.ToDecimal(row["PRIMTOTA"]),

                    nomAssure = row["NOM_SOUSCRIPTEUR"]?.ToString(),

                };

                return Ok(result);
            }
            catch (OracleNetworkException ex)
            {
                _logger.LogError(ex, "[EndPoint {Route}] Oracle indisponible", descRoute);
                return StatusCode(503, GeneraleRetour.BuildProblemResponse(
                    new GeneraleRetour
                    {
                        status = 503,
                        detail = "Le service est temporairement indisponible. Veuillez réessayer dans quelques instants."
                    },
                    instance: HttpContext.Request.Path));

            }
            catch (Exception ex)
            {

                _logger.LogError(ex, "[EndPoint {Route}] Erreur lors de la récupération du détail de la police", descRoute);

                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(detail: "Une erreur est survenue lors de la récupération de la police.", instance: HttpContext.Request.Path));

            }
        }


        [Authorize]
        [HttpPost("polices")]
        public async Task<IActionResult> GetDetailQuittanceByNumeroPolice([FromBody] searchPoliceDto body)
        {

            string descRoute = $"Détail de la police";
            try
            {
                t_user dataUser = GetInfoUser();

                await _traceService.TraceActionAsync(TYPE_ACTION.CONSULTER_DETAIL_POLICE, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Consulter le détail de la police : {body.codeIntermediaire} - {body.numPolice} - {body.numAvenant}");


                if (body == null)
                {
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Le corps de la requête est manquant.", instance: HttpContext.Request.Path));
                }

                if (string.IsNullOrWhiteSpace(body.codeIntermediaire))
                {
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Le code de l'intermédiaire est obligatoire.", instance: HttpContext.Request.Path));
                }

                if (string.IsNullOrWhiteSpace(body.numPolice))
                {
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Le numéro de la police est obligatoire.", instance: HttpContext.Request.Path));
                }




                // ==========================================
                // 1. RECHERCHE DES INFORMATIONS DE QUITTANCE
                // ==========================================

                string sql = @"
            SELECT
                q.NUMEQUIT,
                q.NUMEPOLI,
                q.CODEINTE,
                q.NUMEAVEN,
                q.PRIMNETT,
                q.PRIMTOTA,
                q.CREE__LE,
                q.CODECATE,
                q.DATEEFFE,
                q.DATEECHE,
                a.CODEASSU,
                a.ADRASSAR,
                TRIM(a.RAISSOCI || ' ' || a.PRENASSU) AS ""NOM_SOUSCRIPTEUR"",
                i.RAISOCIN
            FROM QUITTANCE q
          
            LEFT JOIN ASSURE a
                ON q.CODEASSU = a.CODEASSU
            LEFT JOIN INTERMEDIAIRE i
                ON q.CODEINTE = i.CODEINTE
            WHERE q.NUMEPOLI = :numPolice AND q.CODTYPQU = 'C' AND q.CODEINTE = :codeIntermediaire AND NVL(q.NUMEAVEN, 0) = NVL(:numAvenant, 0)";

                var parameters = new Dictionary<string, object>
        {
            { ":numPolice", body.numPolice?.Trim() },
            { ":codeIntermediaire", body.codeIntermediaire?.Trim() },
            { ":numAvenant", body.numAvenant?.Trim() }
        };

                // Restriction selon les habilitations
                if (User.HasScope(Scopes.utilisateur) ||
                    User.HasScope(Scopes.responsable_intermediaire) ||
                    User.HasScope(Scopes.bureau_direct))
                {
                    string codeInte = dataUser.r_site?.r_code;

                    if (string.IsNullOrWhiteSpace(codeInte))
                        return Forbid();

                    sql += " AND q.CODEINTE = :codeIntermediaire";

                    parameters[":codeIntermediaire"] = codeInte;
                }

                var rows = await _oracleService.ExecuteQueryAsync(
                    sql, parameters);

                if (rows == null || !rows.Any())
                {
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "La police est introuvable dans le système métier", instance: HttpContext.Request.Path));
                }

                var row = rows.First();



                if (row.ContainsKey("NUMEQUIT") &&
                    int.TryParse(row["NUMEQUIT"]?.ToString(), out int numEquit) &&
                    numEquit < 0)
                {
                    return Conflict(GeneraleRetour.BuildConflict(
                        detail: "La police n'est pas encore validée, veuillez la valider dans l'outil métier.",
                        instance: HttpContext.Request.Path
                    ));
                }

                var result = new PoliceResponseDto
                {
                    numPolice = row["NUMEPOLI"]?.ToString(),
                    numQuittance = row["NUMEQUIT"]?.ToString(),
                    numAvenant = row["NUMEAVEN"]?.ToString(),

                    codeIntermediaire = row["CODEINTE"]?.ToString(),
                    nomIntermediaire = row["RAISOCIN"]?.ToString(),

                    dateEffet = row["DATEEFFE"] == null || row["DATEEFFE"] == DBNull.Value ? null : Convert.ToDateTime(row["DATEEFFE"]),
                    dateEcheance = row["DATEECHE"] == null || row["DATEECHE"] == DBNull.Value ? null : Convert.ToDateTime(row["DATEECHE"]),

                    dateCreation = row["CREE__LE"] == null ||
                                   row["CREE__LE"] == DBNull.Value
                        ? null : Convert.ToDateTime(row["CREE__LE"]),

                    primeNette = row["PRIMNETT"] == null ||
                                 row["PRIMNETT"] == DBNull.Value
                        ? null : Convert.ToDecimal(row["PRIMNETT"]),

                    primeTotale = row["PRIMTOTA"] == null ||
                                  row["PRIMTOTA"] == DBNull.Value
                        ? null : Convert.ToDecimal(row["PRIMTOTA"]),

                    nomAssure = row["NOM_SOUSCRIPTEUR"]?.ToString(),

                };

                return Ok(result);
            }
            catch (OracleNetworkException ex)
            {
                _logger.LogError(ex, "[EndPoint {Route}] Oracle indisponible", descRoute);
                return StatusCode(503, GeneraleRetour.BuildProblemResponse(
                    new GeneraleRetour
                    {
                        status = 503,
                        detail = "Le service est temporairement indisponible. Veuillez réessayer dans quelques instants."
                    },
                    instance: HttpContext.Request.Path));

            }
            catch (Exception ex)
            {

                _logger.LogError(ex, "[EndPoint {Route}] Erreur lors de la récupération du détail de la police", descRoute);

                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(detail: "Une erreur est survenue lors de la récupération de la police.", instance: HttpContext.Request.Path));

            }
        }


        [Authorize]
        [HttpGet("polices/{numQuittance}/vehicules")]
        public async Task<IActionResult> GetDetailQuittanceVehicules([FromRoute] string numQuittance, [FromQuery] int page = 1, [FromQuery] int limit = 1000, [FromQuery] string? search = null)
        {
            string descRoute = $"Détail des véhicules de la quittance {numQuittance} (page {page}, limit {limit})";
            try
            {


                // 1. Validation des paramètres
                if (string.IsNullOrWhiteSpace(numQuittance))
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Le numéro de quittance est obligatoire.", instance: HttpContext.Request.Path));


                if (page < 1) page = 1;
                if (limit < 1) limit = 1000;

                descRoute = $"Détail des véhicules de la quittance {numQuittance} (page {page}, limit {limit})";


                int offset = (page - 1) * limit;
                int maxRow = offset + limit;

                // 2. Informations utilisateur
                t_user dataUser = GetInfoUser();
                await _traceService.TraceActionAsync(TYPE_ACTION.CONSULTER_DETAIL_POLICE, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Consulter la liste des véhicules (page {page}, limit {limit} de la police : {numQuittance}");


                // 3. Récupération des informations de la quittance
                string sqlQuittance = @"
            SELECT
                q.NUMEquit AS NUMEQUIT,
                q.NUMEPOLI AS NUMEPOLI,
                q.CODEINTE AS CODEINTE,
                q.NUMEAVEN AS NUMEAVEN
            FROM QUITTANCE q
           
            WHERE q.CODTYPQU = 'C' AND q.NUMEquit = :numEquit
        ";

                var parametersQuittance = new Dictionary<string, object>
        {
            { ":numEquit", numQuittance }
        };

                // Restriction des données selon les scopes
                if (User.IsInRole(Scopes.utilisateur) ||
                    User.IsInRole(Scopes.responsable_intermediaire) ||
                    User.IsInRole(Scopes.bureau_direct))
                {
                    if (string.IsNullOrWhiteSpace(dataUser.r_site?.r_code))
                        return Forbid();

                    sqlQuittance += " AND q.CODEINTE = :codeInteUser ";

                    parametersQuittance.Add(":codeInteUser", dataUser.r_site.r_code);
                }

                var quittanceRows = await _oracleService.ExecuteQueryAsync(
                    sqlQuittance,
                    parametersQuittance
                );

                if (quittanceRows == null || !quittanceRows.Any())
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "La police est introuvable dans le système métier", instance: HttpContext.Request.Path));


                var quittance = quittanceRows.First();


                var row = quittanceRows.First();

                if (row.ContainsKey("NUMEQUIT") &&
                    int.TryParse(row["NUMEQUIT"]?.ToString(), out int numEquit) &&
                    numEquit > 0)
                {
                    return Conflict(GeneraleRetour.BuildConflict(
                        detail: "La police n'est pas encore validée, veuillez la valider dans l'outil métier.",
                        instance: HttpContext.Request.Path
                    ));
                }





                string numeroQuittance = Convert.ToString(quittance["NUMEQUIT"]) ?? "";
                string numeroPolice = Convert.ToString(quittance["NUMEPOLI"]) ?? "";
                string codeIntermediaire = Convert.ToString(quittance["CODEINTE"]) ?? "";
                string numeroAvenant = Convert.ToString(quittance["NUMEAVEN"]) ?? "";

                if (string.IsNullOrWhiteSpace(numeroAvenant))
                    numeroAvenant = "0";

                // 4. Paramètres de recherche

                var parametersRisques = new Dictionary<string, object>
                {
                    { ":numEquit", numeroQuittance },
                    { ":codeInte", codeIntermediaire },
                    { ":numPolice", numeroPolice },
                    { ":numAvenant", numeroAvenant }
                };

                // Recherche immatriculation ou châssis
                string filtreSearch = "";

                if (!string.IsNullOrWhiteSpace(search))
                {
                    filtreSearch = @"
        AND (
            UPPER(NVL(vr.NUMEIMMA, ' ')) LIKE :search
            OR UPPER(NVL(vr.NUMECHAS, ' ')) LIKE :search
        )";

                    parametersRisques.Add(
                        ":search",
                        "%" + search.Trim().ToUpperInvariant() + "%"
                    );
                }

                // Requête de comptage
                string sqlCount = @"
    SELECT COUNT(*) AS NB
    FROM RISQUE vr
    WHERE vr.CODEINTE = :codeInte
      AND vr.NUMEPOLI = :numPolice
      AND NVL(vr.AVENMODI,0) = NVL(:numAvenant,0)
" + filtreSearch;

                var countRows = await _oracleService.ExecuteQueryAsync(
                    sqlCount,
                    parametersRisques
                );

                int total = 0;

                if (countRows != null && countRows.Any())
                {
                    var totalValue = countRows.First()["NB"];

                    if (totalValue != null && totalValue != DBNull.Value)
                        total = Convert.ToInt32(totalValue);
                }

                // Aucun résultat
                if (total == 0)
                {
                    return Ok(
                        PaginatedResponse<risqueResponseDto>.Create(
                            new List<risqueResponseDto>(),
                            0,
                            page,
                            limit
                        )
                    );
                }

                //
                string SqlDetailRisques = @"
SELECT

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'GENRE_AUTO'
          AND md.CODESOUR = vr.CODGENAU
    ), 'NA') AS ""genre_vehicule"",

    vr.NUMEIMMA AS ""numero_immatriculation"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'TYPE_VEHICULE'
          AND md.CODESOUR = vr.CODGENAU
    ), 'NA') AS ""type_vehicule"",

    NVL(vr.TYPEVEHI, 'NA') AS ""model_vehicule"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'CATEGORIE'
          AND md.CODESOUR = vr.CATERISQ
    ), 'NA') AS ""categorie_vehicule"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'USAGE_AUTO'
          AND md.CODESOUR = vr.CODUSAAU
    ), 'NA') AS ""usage_vehicule"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'SOURCE_ENERGIE'
          AND md.CODESOUR = vr.TYPEMOTE
    ), 'NA') AS ""source_energie"",

    TO_CHAR(vr.NOMBPLAC) AS ""nombre_place"",

    vr.MARQVEHI AS ""marque_vehicule"",

    NVL(vr.CYLIVEHI, 0) AS ""cylindree"",

    NVL(vr.PUISVEHI, 0) AS ""puissance_fiscale"",

    NVL(vr.NUMECHAS, 'NA') AS ""numero_chassi"",

    NVL(vr.NUMEMOTE, 'NA') AS ""numero_moteur"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'TYPE_ASSURE'
          AND md.CODESOUR = s.GENRASSU
    ), 'NA') AS ""type_assure"",

    NVL(s.TELPORAS, s.TELEASSU) AS ""tel_assure"",

    NVL(s.MAILASSU, 'na@gmail.com') AS ""adresse_mail_assure"",

    NVL(vr.POIDVEHI * 1000, 0) AS ""charge_utile"",

       vr.MARQREMO,
  vr.TYPEREMO ,
  vr.CHASREMO ,
  vr.ANNEREMO ,
  vr.MATRREMO ,
  vr.CHAUTIRE ,

 

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'CATEGORIESOCIOPROF'
          AND md.CODESOUR = s.COCASOPR
    ), 'NA') AS ""profession_assure"",

    (
        SELECT TO_CHAR(NVL(ROUND(SUM(pr.PRIMNETT)), 0))
        FROM PRIME_GARANTIE pr
        WHERE pr.NUMEQUIT = :numEquit
          AND pr.CODERISQ = vr.CODERISQ
          AND pr.CODEGARA IN (
              SELECT gg.CODEGARA
              FROM GARANTIE gg
              WHERE gg.CODECATE = vr.CATERISQ
                AND gg.NATUGARA = 'RC'
          )
    ) AS ""rc"",

    'NA' AS ""garantie"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'ZONE_TRANSPORT'
          AND md.CODESOUR = vr.CODZONTR
    ), 'NA') AS ""zone_circulation"",

    TO_CHAR(vr.DATE_MEC, 'YYYY-MM-DD') AS ""date_prem_mise_circ"",

    TO_CHAR(ROUND(NVL(vr.CAPRIS01, 0))) AS ""valeur_neuve"",

    TO_CHAR(ROUND(NVL(vr.CAPRIS02, 0))) AS ""valeur_venale"",

    (
        SELECT TO_CHAR(NVL(ROUND(SUM(pr.PRIMNETT)), 0))
        FROM PRIME_GARANTIE pr
        WHERE pr.NUMEQUIT = :numEquit
          AND pr.CODERISQ = vr.CODERISQ
          AND pr.CODEGARA NOT IN (
              SELECT gg.CODEGARA
              FROM GARANTIE gg
              WHERE gg.CODECATE = vr.CATERISQ
                AND gg.NATUGARA = 'RC'
          )
    ) AS ""montant_autres_garanties"",

    (
        SELECT TO_CHAR(NVL(ROUND(SUM(pr.PRIMNETT)), 0))
        FROM PRIME_GARANTIE pr
        WHERE pr.NUMEQUIT = :numEquit
          AND pr.CODERISQ = vr.CODERISQ
    ) AS ""prime_nette_tot"",

    (
        CASE
            WHEN (
                SELECT COUNT(DISTINCT pr.CODERISQ)
                FROM PRIME_GARANTIE pr
                WHERE pr.NUMEQUIT = :numEquit
            ) = 1
            THEN (
                SELECT TO_CHAR(NVL(MAX(q.ACCEQUIT), 0))
                FROM QUITTANCE q
                WHERE q.NUMEQUIT = :numEquit
            )
            ELSE (
                SELECT TO_CHAR(NVL(MAX(v.ACCEQUIT), 0))
                FROM V_CH_AFFAIRE_GARANTIE v
                WHERE v.NUMEQUIT = :numEquit
                  AND v.CODERISQ = vr.CODERISQ
            )
        END
    ) AS ""montant_accessoires"",

    NVL((
        CASE
            WHEN (
                SELECT COUNT(DISTINCT pr.CODERISQ)
                FROM PRIME_GARANTIE pr
                WHERE pr.NUMEQUIT = :numEquit
            ) = 1
            THEN (
                SELECT TO_CHAR(ROUND(SUM(
                    CASE
                        WHEN tx.REGRTAXE = 1 THEN q.TAXEQUI1
                        WHEN tx.REGRTAXE = 2 THEN q.TAXEQUI2
                        WHEN tx.REGRTAXE = 3 THEN q.TAXEQUI3
                        WHEN tx.REGRTAXE = 4 THEN q.TAXEQUI4
                        WHEN tx.REGRTAXE = 5 THEN q.TAXEQUI5
                        ELSE 0
                    END
                )))
                FROM QUITTANCE q
                CROSS JOIN (
                    SELECT REGRTAXE
                    FROM TYPE_TAXE
                    WHERE NATTYPTA NOT IN ('F')
                ) tx
                WHERE q.NUMEQUIT = :numEquit
            )
            ELSE (
                SELECT TO_CHAR(ROUND(
                    NVL(SUM(v.TAXEACCE), 0) +
                    NVL(SUM(
                        CASE
                            WHEN tx.REGRTAXE = 1 THEN v.TAXEPRI1
                            WHEN tx.REGRTAXE = 2 THEN v.TAXEPRI2
                            WHEN tx.REGRTAXE = 3 THEN v.TAXEPRI3
                            WHEN tx.REGRTAXE = 4 THEN v.TAXEPRI4
                            WHEN tx.REGRTAXE = 5 THEN v.TAXEPRI5
                            ELSE 0
                        END
                    ), 0)
                ))
                FROM V_CH_AFFAIRE_GARANTIE v
                CROSS JOIN (
                    SELECT REGRTAXE
                    FROM TYPE_TAXE
                    WHERE NATTYPTA NOT IN ('F')
                ) tx
                WHERE v.NUMEQUIT = :numEquit
                  AND v.CODERISQ = vr.CODERISQ
            )
        END
    ), 0) AS ""montant_taxes"",



   NVL((
        SELECT MAX(md.CODEDEST) FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100 AND md.NOM_TABL = 'TYPE_VEHICULE'
          AND md.CODESOUR = 'RM'
    ), '') AS ""type_vehicule_remo"",

'RM' AS ""CODGENAUREMO"",



    

    NVL((
        SELECT TO_CHAR(ROUND(NVL(SUM(
            CASE
                WHEN tx.REGRTAXE = 1 THEN pr.TAXEPRI1
                WHEN tx.REGRTAXE = 2 THEN pr.TAXEPRI2
                WHEN tx.REGRTAXE = 3 THEN pr.TAXEPRI3
                WHEN tx.REGRTAXE = 4 THEN pr.TAXEPRI4
                WHEN tx.REGRTAXE = 5 THEN pr.TAXEPRI5
                ELSE 0
            END
        ), 0)))
        FROM PRIME_GARANTIE pr
        CROSS JOIN (
            SELECT REGRTAXE
            FROM TYPE_TAXE
            WHERE NATTYPTA IN ('C')
        ) tx
        WHERE pr.NUMEQUIT = :numEquit
          AND pr.CODERISQ = vr.CODERISQ
    ), 0) AS ""montant_carte_brune"",

    NVL((
        CASE
            WHEN (
                SELECT COUNT(DISTINCT pr.CODERISQ)
                FROM PRIME_GARANTIE pr
                WHERE pr.NUMEQUIT = :numEquit
            ) = 1
            THEN (
                SELECT TO_CHAR(ROUND(SUM(
                    CASE
                        WHEN tx.REGRTAXE = 1 THEN q.TAXEQUI1
                        WHEN tx.REGRTAXE = 2 THEN q.TAXEQUI2
                        WHEN tx.REGRTAXE = 3 THEN q.TAXEQUI3
                        WHEN tx.REGRTAXE = 4 THEN q.TAXEQUI4
                        WHEN tx.REGRTAXE = 5 THEN q.TAXEQUI5
                        ELSE 0
                    END
                )))
                FROM QUITTANCE q
                CROSS JOIN (
                    SELECT REGRTAXE
                    FROM TYPE_TAXE
                    WHERE NATTYPTA IN ('F')
                ) tx
                WHERE q.NUMEQUIT = :numEquit
            )
            ELSE (
                SELECT TO_CHAR(ROUND(SUM(
                    CASE
                        WHEN tx.REGRTAXE = 1 THEN v.TAXEPRI1
                        WHEN tx.REGRTAXE = 2 THEN v.TAXEPRI2
                        WHEN tx.REGRTAXE = 3 THEN v.TAXEPRI3
                        WHEN tx.REGRTAXE = 4 THEN v.TAXEPRI4
                        WHEN tx.REGRTAXE = 5 THEN v.TAXEPRI5
                        ELSE 0
                    END
                )))
                FROM V_CH_AFFAIRE_GARANTIE v
                CROSS JOIN (
                    SELECT REGRTAXE
                    FROM TYPE_TAXE
                    WHERE NATTYPTA IN ('F')
                ) tx
                WHERE v.NUMEQUIT = :numEquit
                  AND v.CODERISQ = vr.CODERISQ
            )
        END
    ), 0) AS ""fga"",

    (
        CASE
            WHEN (
                SELECT COUNT(DISTINCT pr.CODERISQ)
                FROM PRIME_GARANTIE pr
                WHERE pr.NUMEQUIT = :numEquit
            ) = 1
            THEN (
                SELECT TO_CHAR(NVL(MAX(q.PRIMTOTA), 0))
                FROM QUITTANCE q
                WHERE q.NUMEQUIT = :numEquit
            )
            ELSE (
                SELECT TO_CHAR(NVL(MAX(v.PRIMTOTA), 0))
                FROM V_CH_AFFAIRE_GARANTIE v
                WHERE v.NUMEQUIT = :numEquit
                  AND v.CODERISQ = vr.CODERISQ
            )
        END
    ) AS ""montant_prime_ttc"",

    NVL(vr.LIBERISQ, s.RAISSOCI || ' ' || s.PRENASSU)
        AS ""nom_assure""

FROM RISQUE vr

LEFT JOIN ASSURE s
    ON s.CODEASSU = vr.CODEASSU

WHERE vr.CODEINTE = :codeInte
  AND vr.NUMEPOLI = :numPolice
  AND NVL(vr.AVENMODI,0) = NVL(:numAvenant,0)
" + filtreSearch + @" ORDER BY vr.CODERISQ";

                // Pagination Oracle
                string sqlRisquesPagine = @"
    SELECT *
    FROM
    (
        SELECT t.*, ROWNUM rn
        FROM
        (
            " + SqlDetailRisques + @" ) t WHERE ROWNUM <= :maxRow ) WHERE rn > :offset";

                var queryParameters = new Dictionary<string, object>(parametersRisques)
                {
                    { ":offset", offset },
                    { ":maxRow", maxRow }
                };

                var risques = await _oracleService.ExecuteQueryAsync(
                    sqlRisquesPagine,
                    queryParameters
                );

                // Mapping DTO

                var listeVehicules = new List<risqueResponseDto>();
                var caracteres = _param_app_settings.immatriculation.charactersToReplace ?? [];

                if (risques != null && risques.Any())
                {
                    foreach (var riskRow in risques)
                    {
                        string? GetText(string column)
                        {
                            var value = riskRow[column];
                            return value == null || value == DBNull.Value ? null : Convert.ToString(value);
                        }


                        var matriculeRemorque = riskRow.ContainsKey("MATRREMO") ? ReplaceString(riskRow["MATRREMO"]?.ToString(), caracteres)?.Trim() : null;



                        var ligneVehicule = new risqueResponseDto
                        {

                            nomAssure = GetText("nom_assure"),
                            cylindree = GetText("cylindree"),
                            puissanceFiscale = GetText("puissance_fiscale"),
                            marqueVehicule = GetText("marque_vehicule"),
                            typeVehicule = GetText("type_vehicule"),
                            numImmatriculation = GetText("numero_immatriculation"),
                            numChassis = GetText("numero_chassi"),
                            numeroMoteur = GetText("numero_moteur"),
                            genreVehicule = GetText("genre_vehicule"),
                            modeleVehicule = GetText("model_vehicule"),
                            usageVehicule = GetText("usage_vehicule"),
                            nbPlace = GetText("nombre_place"),
                            valeurNeuve = GetText("valeur_neuve"),
                            valeurVenale = GetText("valeur_venale"),

                            telAssure = GetText("tel_assure"),
                            typeAssure = GetText("type_assure"),
                            mailAssure = GetText("adresse_mail_assure"),
                            chargeUtile = GetText("charge_utile"),
                            professionAssure = GetText("profession_assure"),

                            zoneCirculation = GetText("zone_circulation"),
                            dateMiseEnCirculation = GetText("date_prem_mise_circ"),
                            sourceEnergie = GetText("source_energie"),

                            rc = GetText("rc"),
                            montantAutresGaranties = GetText("montant_autres_garanties"),
                            primeNette = GetText("prime_nette_tot"),
                            montantAccessoires = GetText("montant_accessoires"),
                            montantTaxes = GetText("montant_taxes"),
                            montantCarteBrune = GetText("montant_carte_brune"),
                            montantPrimeTtc = GetText("montant_prime_ttc"),
                            fga = GetText("fga"),
                            isRemorque = false
                        };


                        // Ajouter la première ligne
                        listeVehicules.Add(ligneVehicule);


                        if (!string.IsNullOrWhiteSpace(matriculeRemorque))
                        {
                            // Dupliquer la demande pour le véhicule remorqué
                            var vehiculeRemorque = new risqueResponseDto
                            {
                                numChassis = GetText("CHASREMO"),
                                marqueVehicule = GetText("MARQREMO"),
                                nbPlace = "1",
                                valeurNeuve = GetText("valeur_neuve"),
                                valeurVenale = GetText("valeur_venale"),
                                
                                modeleVehicule = GetText("TYPEREMO"),

                                nomAssure = GetText("nom_assure"),
                                cylindree = GetText("cylindree"),
                                puissanceFiscale = GetText("puissance_fiscale"),
                                typeVehicule = GetText("type_vehicule"),
                                numImmatriculation = GetText("MATRREMO"),
                                numeroMoteur = GetText("numero_moteur"),
                                genreVehicule = GetText("CODGENAUREMO"),
                                usageVehicule = ligneVehicule.usageVehicule,
                                dateMiseEnCirculation = GetText("ANNEREMO"),

                                telAssure = ligneVehicule.telAssure,
                                typeAssure = ligneVehicule.typeAssure,
                                mailAssure = ligneVehicule.mailAssure,
                                chargeUtile = ligneVehicule.chargeUtile,
                                professionAssure = ligneVehicule.professionAssure,

                                zoneCirculation = ligneVehicule.zoneCirculation,
                                sourceEnergie = ligneVehicule.sourceEnergie,

                                rc = "0",
                                montantAutresGaranties = "0",
                                primeNette = "0",
                                montantAccessoires = "0",
                                montantTaxes = "0",
                                montantCarteBrune = "0",
                                montantPrimeTtc = "2000",
                                fga = "0",
                                isRemorque = true,

                            };

                            listeVehicules.Add(vehiculeRemorque);
                        }
                    }



                
            }


                // 9. Réponse paginée
                return Ok(
                    PaginatedResponse<risqueResponseDto>.Create(
                        listeVehicules,
                        total,
                        page,
                        limit
                    )
                );
            }
            catch (OracleNetworkException ex)
            {
                _logger.LogError(ex, "[EndPoint {Route}] Oracle indisponible", descRoute);
                return StatusCode(503, GeneraleRetour.BuildProblemResponse(
                    new GeneraleRetour
                    {
                        status = 503,
                        detail = "Le service est temporairement indisponible. Veuillez réessayer dans quelques instants."
                    },
                    instance: HttpContext.Request.Path));

            }

            catch (Exception ex)
            {
                _logger.LogError(ex, "[EndPoint {Route}] Erreur inattendue", descRoute);
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(detail: "Une erreur est survenue lors de la récupération des véhicules.", instance: HttpContext.Request.Path));

            }
        }


        [Authorize]
        [HttpPost("souscriptions")]
        public async Task<IActionResult> FaireUneSouscription([FromBody] souscriptionDto body)
        {
            string descRoute = "Faire une souscription";

            try
            {
                // =====================================================
                // 1. UTILISATEUR CONNECTÉ ET TRAÇABILITÉ
                // =====================================================

                t_user dataUser = GetInfoUser();


                if (body == null)
                {
                    return BadRequest(GeneraleRetour.BuildBadRequest(detail: "Les informations de souscription sont obligatoires", instance: HttpContext.Request.Path));
                }

                if (string.IsNullOrWhiteSpace(body.numQuittance))
                {
                    return BadRequest(
                        GeneraleRetour.BuildBadRequest(
                            detail: "Le numéro de la quittance est obligatoire",
                            instance: HttpContext.Request.Path
                        )
                    );
                }

                await _traceService.TraceActionAsync(TYPE_ACTION.FAIRE_UNE_SOUCRIPTION, userId: dataUser.r_id, userEmail: dataUser.r_email, description: "Faire une souscription de la police : quittance : " + body.numQuittance);


                int UserId = body.userId.Value;

                if (UserId <= 0)
                    UserId = dataUser.r_id;

                // =====================================================
                // 2. RECHERCHE DE L'INTERMEDIAIRE
                // =====================================================

                string numQuittance = body.numQuittance.Trim();
                string sqlQuittance = @"SELECT q.NUMEQUIT, q.NUMEPOLI,q.NUMEAVEN, q.CODEINTE FROM QUITTANCE q WHERE q.NUMEQUIT = :numQuittance AND q.CODTYPQU = 'C'";

                var parametreQuittance = new Dictionary<string, object>
                {
                    { ":numQuittance", numQuittance }
                };

                // Restriction selon les habilitations
                if (User.HasScope(Scopes.utilisateur) || User.HasScope(Scopes.responsable_intermediaire) || User.HasScope(Scopes.bureau_direct))
                {
                    string codeInte = dataUser.r_site?.r_code;

                    if (string.IsNullOrWhiteSpace(codeInte))
                        return Forbid();

                    sqlQuittance += " AND q.CODEINTE = :codeIntermediaire";

                    parametreQuittance.Add(":codeIntermediaire", codeInte);
                }

                var rowsQuittance = await _oracleService.ExecuteQueryAsync(sqlQuittance, parametreQuittance);

                if (rowsQuittance == null || !rowsQuittance.Any())
                {
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "La police est introuvable dans le système métier.", instance: HttpContext.Request.Path));
                }

                var rowQuittance = rowsQuittance.First();


                if (rowQuittance.ContainsKey("NUMEQUIT") &&
                    int.TryParse(rowQuittance["NUMEQUIT"]?.ToString(), out int numEquit) &&
                    numEquit < 0)
                {
                    return Conflict(GeneraleRetour.BuildConflict(
                        detail: "La police n'est pas encore validée, veuillez la valider dans l'outil métier.",
                        instance: HttpContext.Request.Path
                    ));
                }


                string codeIntermediaire = rowQuittance["CODEINTE"]?.ToString();
                string numPolice = rowQuittance["NUMEPOLI"]?.ToString();
                string numAvenant = rowQuittance["NUMEAVEN"]?.ToString();




                // RECHERCHE DE LA POLICE CORRESPONDANTE POUR RECUPERER LE BONUS ET LE MALUS

                string sqlPolice = @"SELECT p.BONUMALU FROM POLICE p WHERE p.CODEINTE = :codeIntermediaire AND p.NUMEPOLI = :numPolice AND NVL(p.AVENMODI,0) = NVL(:numAvenant,0)";

                var parametrePolice = new Dictionary<string, object>
                {
                    { ":codeIntermediaire", codeIntermediaire },
                    { ":numPolice", numPolice },
                    { ":numAvenant", numAvenant }
                };


                var rowsPolice = await _oracleService.ExecuteQueryAsync(sqlPolice, parametrePolice);

                decimal bonusMalusValue = 0; // Valeur par défaut si la police n'est pas trouvée

                if (rowsPolice != null && rowsPolice.Any())
                {
                    var rowPolice = rowsPolice.First();
                    var bonusMalus = rowPolice.TryGetValue("BONUMALU", out var value) ? value?.ToString() ?? "1" : "1";

                    bonusMalusValue = 100 * (1 - decimal.Parse(
                        bonusMalus,
                        CultureInfo.GetCultureInfo("fr-FR")
                    ));

                }


                DateTime? dateEffetQuittance =
                    rowQuittance.ContainsKey("DATEEFFE")
                    && DateTime.TryParse(rowQuittance["DATEEFFE"]?.ToString(), out var dateEffet)
                        ? dateEffet
                        : null;

                DateTime? dateEcheanceQuittance =
                   rowQuittance.ContainsKey("DATEEFFE")
                   && DateTime.TryParse(rowQuittance["DATEEFFE"]?.ToString(), out var dateEcheance)
                       ? dateEcheance
                       : null;

                var intermediaire = await _dbContext.t_site
                    .FirstOrDefaultAsync(x =>
                        x.r_code == codeIntermediaire &&
                        x.r_is_delete != true
                    );

                if (intermediaire == null)
                {
                    return NotFound(
                        GeneraleRetour.BuildNotFound(
                            detail: "Intermédiaire introuvable",
                            instance: HttpContext.Request.Path
                        )
                    );
                }

                if (string.IsNullOrWhiteSpace(intermediaire.r_code_eAtci))
                {
                    return BadRequest(
                        GeneraleRetour.BuildBadRequest(
                            detail: "Le code e-ATCI de l'intermédiaire est manquant",
                            instance: HttpContext.Request.Path
                        )
                    );
                }

                if (dateEffetQuittance < DateTime.Today)
                {
                    return BadRequest(
                        GeneraleRetour.BuildBadRequest(
                            detail: "La date d'effet de la police est antérieure à la date du jour",
                            instance: HttpContext.Request.Path
                        )
                    );
                }

                // =====================================================
                // 2. RECHERCHE DU COMPTE D'EDITION
                // =====================================================


                var userEdition = await _dbContext.t_user
                   .FirstOrDefaultAsync(x =>
                       x.r_id == UserId &&
                       x.r_is_delete != true
                   );

                if (userEdition == null)
                {
                    return NotFound(
                        GeneraleRetour.BuildNotFound(
                            detail: "Compte d'édition introuvable",
                            instance: HttpContext.Request.Path
                        )
                    );
                }

                if (string.IsNullOrWhiteSpace(userEdition.r_code_eAtci))
                {
                    return BadRequest(
                        GeneraleRetour.BuildBadRequest(
                            detail: "Le code e-ATCI du compte d'édition est manquant",
                            instance: HttpContext.Request.Path
                        )
                    );
                }

                // =====================================================
                // 3. PARAMETRES ORACLE
                // =====================================================

                // Valeur provisoire reprise de la requête originale.
                // À remplacer par la véritable règle de récupération
                // de la quittance.

                // Recherche de la quittance associée à la police et à l'avenant





                var parameters = new Dictionary<string, object>
                {
                    { ":numQuittance", body.numQuittance.Trim() }
                };

                // =====================================================
                // 4. REQUETE ORACLE
                // =====================================================





                string reqSql = @"
SELECT TO_CHAR(SYSDATE, 'YYYY-MM-DD') AS ""date_demande_edition"",

    TO_CHAR(SYSDATE, 'YYYY-MM-DD')
        AS ""date_souscription"",

    CASE
        WHEN q.DATEEFFE < SYSDATE
        THEN TO_CHAR(SYSDATE, 'YYYY-MM-DD')
        ELSE TO_CHAR(q.DATEEFFE, 'YYYY-MM-DD')
    END AS ""date_effet"",

    TO_CHAR(q.DATEECHE, 'YYYY-MM-DD')
        AS ""date_echeance"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'GENRE_AUTO'
          AND md.CODESOUR = vr.CODGENAU
    ), 'NA') AS ""genre_vehicule"",

    vr.NUMEIMMA AS ""numero_immatriculation"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'TYPE_VEHICULE'
          AND md.CODESOUR = vr.CODGENAU
    ), 'NA') AS ""type_vehicule"",

    NVL(vr.TYPEVEHI, 'NA')
        AS ""model_vehicule"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'CATEGORIE'
          AND md.CODESOUR = vr.CATERISQ
    ), 'NA') AS ""categorie_vehicule"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'USAGE_AUTO'
          AND md.CODESOUR = vr.CODUSAAU
    ), 'NA') AS ""usage_vehicule"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'SOURCE_ENERGIE'
          AND md.CODESOUR = vr.TYPEMOTE
    ), 'NA') AS ""source_energie"",

    TO_CHAR(vr.NOMBPLAC)
        AS ""nombre_place"",

    vr.MARQVEHI AS ""marque_vehicule"",

    NVL(vr.NUMECHAS, 'NA')
        AS ""numero_chassis"",

    NVL(vr.NUMEMOTE, 'NA')
        AS ""numero_moteur"",

    NVL(s.REGICOMM, 'NA')
        AS ""numero_rccm"",

    NVL((
        SELECT MAX(i.RAISOCIN)
        FROM INTERMEDIAIRE i
        WHERE i.CODEINTE =  q.CODEINTE
    ), 'NA') AS ""bureau_enregistreur"",

    TRIM(s.RAISSOCI || ' ' || s.PRENASSU)
        AS ""nom_souscripteur"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'TYPE_SOUSCRIPTEUR'
          AND md.CODESOUR = s.GENRASSU
    ), 'NA') AS ""type_souscripteur"",

    NVL(s.MAILASSU, 'na@gmail.com')
        AS ""adresse_mail_souscripteur"",

    NVL(s.TELPORAS, s.TELEASSU)
        AS ""tel_souscripteur"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'TYPE_ASSURE'
          AND md.CODESOUR = s.GENRASSU
    ), 'NA') AS ""type_assure"",

    q.CODEINTE || '/' || q.NUMEPOLI
        AS ""numero_police"",

    NVL(s.TELPORAS, s.TELEASSU)
        AS ""tel_assure"",

      NVL(s.MAILASSU, 'na@gmail.com')
        AS ""adresse_mail_assure"",

NVL(vr.POIDVEHI * 1000, 0) AS ""charge_utile"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'CATEGORIESOCIOPROF'
          AND md.CODESOUR = s.COCASOPR
    ), 'NA') AS ""profession_assure"",

    NVL((
        SELECT MAX(ti.LIBTYPIN)
        FROM INTERMEDIAIRE i
        JOIN TYPE_INTERMEDIAIRE ti
          ON ti.CODTYPIN = i.CODTYPIN
        WHERE i.CODEINTE = q.CODEINTE
    ), 'NA') AS ""type_point_vente_compagnie"",

    TO_CHAR(q.CODEINTE)
        AS ""code_point_vente_compagnie"",

    NVL((
        SELECT MAX(i.RAISOCIN)
        FROM INTERMEDIAIRE i
        WHERE i.CODEINTE = q.CODEINTE
    ), 'NA') AS ""denom_point_vente"",

    (
        SELECT TO_CHAR(NVL(ROUND(SUM(NVL(pr.PRIMNETT,0) )), 0))
        FROM PRIME_GARANTIE pr
        WHERE pr.NUMEQUIT = :numQuittance
          AND pr.CODERISQ = vr.CODERISQ
          AND pr.CODEGARA  = 'RC'
    ) AS ""rc"",

    'NA' AS ""garantie"",


 (select VALERUBR
from DETAIL_GARANTIE_ACCORDEE
where CODEGARA = 'RC'
and CODRUBTA = 'RSSP'
and CODEINTE = vr.CODEINTE
and NVL(AVENMODI,0) =  NVL(vr.AVENMODI, 0)
and  NUMEPOLI = vr.NUMEPOLI
and CODERISQ = vr.CODERISQ

) as ""reduction_cp"",


    q.CODEINTE || '/' || q.NUMEPOLI
        AS ""contrat"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'ZONE_TRANSPORT'
          AND md.CODESOUR = vr.CODZONTR
    ), 'NA') AS ""zone_circulation"",

    TO_CHAR(vr.DATE_MEC, 'YYYY-MM-DD')
        AS ""date_prem_mise_circ"",

    TO_CHAR(ROUND(NVL(vr.CAPRIS01, 0)))
        AS ""valeur_neuve"",

    TO_CHAR(ROUND(NVL(vr.CAPRIS02, 0)))
        AS ""valeur_venale"",

 NVL(vr.CYLIVEHI, 0) AS ""cylindree"",

    NVL(vr.PUISVEHI, 0) AS ""puissance_fiscale"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'NATURE_DOCUMENT'
          AND md.CODESOUR = (
              SELECT MAX(dc.NATUDOCU)
              FROM DOC_CATEGORIE dc
              WHERE dc.CODTYPDO = 'AD'
                AND dc.CODECATE = q.CODECATE
                AND dc.CODE_EDI = 100
          )
    ), 'NA') AS ""code_nature_attestation"",

    (
        SELECT TO_CHAR(NVL(ROUND(SUM(pr.PRIMNETT)), 0))
        FROM PRIME_GARANTIE pr
        WHERE pr.NUMEQUIT = :numQuittance
          AND pr.CODERISQ = vr.CODERISQ
          AND pr.CODEGARA NOT IN (
              SELECT gg.CODEGARA
              FROM GARANTIE gg
              WHERE gg.CODECATE = vr.CATERISQ
                AND gg.NATUGARA = 'RC'
          )
    ) AS ""montant_autres_garanties"",

    (
        SELECT TO_CHAR(NVL(ROUND(SUM(pr.PRIMNETT)), 0))
        FROM PRIME_GARANTIE pr
        WHERE pr.NUMEQUIT = :numQuittance
          AND pr.CODERISQ = vr.CODERISQ
    ) AS ""prime_nette_tot"",

    (
        CASE
            WHEN (
                SELECT COUNT(DISTINCT pr.CODERISQ)
                FROM PRIME_GARANTIE pr
                WHERE pr.NUMEQUIT = :numQuittance
            ) = 1
            THEN (
                SELECT TO_CHAR(NVL(MAX(q.ACCEQUIT), 0))
                FROM QUITTANCE q
                WHERE q.NUMEQUIT = :numQuittance
            )
            ELSE (
                SELECT TO_CHAR(NVL(MAX(v.ACCEQUIT), 0))
                FROM V_CH_AFFAIRE_GARANTIE v
                WHERE v.NUMEQUIT = :numQuittance
                  AND v.CODERISQ = vr.CODERISQ
            )
        END
    ) AS ""montant_accessoires"",
  q.DATEEFFE,q.DATEECHE, q.CODEINTE, q.NUMEPOLI,
        q.NUMEAVEN,
        vr.POIDVEHI,
        vr.NUMEMOTE,
        vr.TYPEMOTE,
        vr.CYLIVEHI,
     vr.VITEVEHI,
    vr.NOMBPLAC,
  vr.MARQVEHI,
  vr.TYPEVEHI ,
  vr.NUMEIMMA,
  vr.NUMECHAS ,
  vr.PUISVEHI ,
  vr.CODEASSU ,
  vr.CATERISQ,
  vr.NUMATTRE,
  vr.CODUSAAU,
         vr.CODERISQ,
         vr.CODGENAU,
         vr.CAPRIS01  as VALEVENA,
  vr.CAPRIS01  as VALENEUF,
  vr.CODZONTR,
 q.CODEINTE as CODINTGE,
 q.CODEASSU,
 s.COCASOPR,
 vr.CODTYPPE  ,
  vr.NUMEPERM   ,
  vr.DATDELPE   ,
  vr.LIEUPERM ,
  vr.MARQREMO,
  vr.TYPEREMO ,
  vr.CHASREMO ,
  vr.ANNEREMO ,
  vr.MATRREMO ,
  vr.CHAUTIRE ,
  vr.DATEENTR ,
  vr.DATE_MEC ,
  vr.CHAUTIRE ,
  vr.SEXERISQ ,
  vr.CODEZONE ,
  vr.REGICOMM ,
  s.GENRASSU,
  s.CODEPROF,

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'GENRE_AUTO'
          AND md.CODESOUR = 'RM'
    ), '') AS ""genre_vehicule_remo"",

    NVL((
        SELECT MAX(md.CODEDEST) FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100 AND md.NOM_TABL = 'TYPE_VEHICULE'
          AND md.CODESOUR = 'RM'
    ), '') AS ""type_vehicule_remo"",

'RM' AS ""CODGENAUREMO"",


NVL(vr.CHAUTIRE * 1000, 0) AS ""charge_utile_remo"",

    NVL((
        CASE
            WHEN (
                SELECT COUNT(DISTINCT pr.CODERISQ)
                FROM PRIME_GARANTIE pr
                WHERE pr.NUMEQUIT = :numQuittance
            ) = 1
            THEN (
                SELECT TO_CHAR(ROUND(SUM(
                    CASE
                        WHEN tx.REGRTAXE = 1 THEN q.TAXEQUI1
                        WHEN tx.REGRTAXE = 2 THEN q.TAXEQUI2
                        WHEN tx.REGRTAXE = 3 THEN q.TAXEQUI3
                        WHEN tx.REGRTAXE = 4 THEN q.TAXEQUI4
                        WHEN tx.REGRTAXE = 5 THEN q.TAXEQUI5
                        ELSE 0
                    END
                )))
                FROM QUITTANCE q
                CROSS JOIN (
                    SELECT REGRTAXE
                    FROM TYPE_TAXE
                    WHERE NATTYPTA NOT IN ('F')
                ) tx
                WHERE q.NUMEQUIT = :numQuittance
            )
            ELSE (
                SELECT TO_CHAR(ROUND(
                    NVL(SUM(v.TAXEACCE), 0) +
                    NVL(SUM(
                        CASE
                            WHEN tx.REGRTAXE = 1 THEN v.TAXEPRI1
                            WHEN tx.REGRTAXE = 2 THEN v.TAXEPRI2
                            WHEN tx.REGRTAXE = 3 THEN v.TAXEPRI3
                            WHEN tx.REGRTAXE = 4 THEN v.TAXEPRI4
                            WHEN tx.REGRTAXE = 5 THEN v.TAXEPRI5
                            ELSE 0
                        END
                    ), 0)
                ))
                FROM V_CH_AFFAIRE_GARANTIE v
                CROSS JOIN (
                    SELECT REGRTAXE
                    FROM TYPE_TAXE
                    WHERE NATTYPTA NOT IN ('F')
                ) tx
                WHERE v.NUMEQUIT = :numQuittance
                  AND v.CODERISQ = vr.CODERISQ
            )
        END
    ), 0) AS ""montant_taxes"",

    NVL((
        SELECT TO_CHAR(ROUND(NVL(SUM(
            CASE
                WHEN tx.REGRTAXE = 1 THEN pr.TAXEPRI1
                WHEN tx.REGRTAXE = 2 THEN pr.TAXEPRI2
                WHEN tx.REGRTAXE = 3 THEN pr.TAXEPRI3
                WHEN tx.REGRTAXE = 4 THEN pr.TAXEPRI4
                WHEN tx.REGRTAXE = 5 THEN pr.TAXEPRI5
                ELSE 0
            END
        ), 0)))
        FROM PRIME_GARANTIE pr
        CROSS JOIN (
            SELECT REGRTAXE
            FROM TYPE_TAXE
            WHERE NATTYPTA IN ('C')
        ) tx
        WHERE pr.NUMEQUIT = :numQuittance
          AND pr.CODERISQ = vr.CODERISQ
    ), 0) AS ""montant_carte_brune"",

    NVL((
        CASE
            WHEN (
                SELECT COUNT(DISTINCT pr.CODERISQ)
                FROM PRIME_GARANTIE pr
                WHERE pr.NUMEQUIT = :numQuittance
            ) = 1
            THEN (
                SELECT TO_CHAR(ROUND(SUM(
                    CASE
                        WHEN tx.REGRTAXE = 1 THEN q.TAXEQUI1
                        WHEN tx.REGRTAXE = 2 THEN q.TAXEQUI2
                        WHEN tx.REGRTAXE = 3 THEN q.TAXEQUI3
                        WHEN tx.REGRTAXE = 4 THEN q.TAXEQUI4
                        WHEN tx.REGRTAXE = 5 THEN q.TAXEQUI5
                        ELSE 0
                    END
                )))
                FROM QUITTANCE q
                CROSS JOIN (
                    SELECT REGRTAXE
                    FROM TYPE_TAXE
                    WHERE NATTYPTA IN ('F')
                ) tx
                WHERE q.NUMEQUIT = :numQuittance
            )
            ELSE (
                SELECT TO_CHAR(ROUND(SUM(
                    CASE
                        WHEN tx.REGRTAXE = 1 THEN v.TAXEPRI1
                        WHEN tx.REGRTAXE = 2 THEN v.TAXEPRI2
                        WHEN tx.REGRTAXE = 3 THEN v.TAXEPRI3
                        WHEN tx.REGRTAXE = 4 THEN v.TAXEPRI4
                        WHEN tx.REGRTAXE = 5 THEN v.TAXEPRI5
                        ELSE 0
                    END
                )))
                FROM V_CH_AFFAIRE_GARANTIE v
                CROSS JOIN (
                    SELECT REGRTAXE
                    FROM TYPE_TAXE
                    WHERE NATTYPTA IN ('F')
                ) tx
                WHERE v.NUMEQUIT = :numQuittance
                  AND v.CODERISQ = vr.CODERISQ
            )
        END
    ), 0) AS ""fga"",

    (
        CASE
            WHEN (
                SELECT COUNT(DISTINCT pr.CODERISQ)
                FROM PRIME_GARANTIE pr
                WHERE pr.NUMEQUIT = :numQuittance
            ) = 1
            THEN (
                SELECT TO_CHAR(NVL(MAX(q.PRIMTOTA), 0))
                FROM QUITTANCE q
                WHERE q.NUMEQUIT = :numQuittance
            )
            ELSE (
                SELECT TO_CHAR(NVL(SUM(v.PRIMTOTA), 0))
                FROM V_CH_AFFAIRE_GARANTIE v
                WHERE v.NUMEQUIT = :numQuittance
                  AND v.CODERISQ = vr.CODERISQ
            )
        END
    ) AS ""montant_prime_ttc"",
NVL(vr.LIBERISQ, s.RAISSOCI || ' ' || s.PRENASSU) AS ""nom_assure""


FROM QUITTANCE q
JOIN ASSURE s
    ON s.CODEASSU = q.CODEASSU

JOIN RISQUE vr
    ON q.CODEINTE = vr.CODEINTE
   AND q.NUMEPOLI = vr.NUMEPOLI
AND  NVL(q.NUMEAVEN,0) = NVL(vr.AVENMODI, 0)

WHERE 
   q.NUMEQUIT = :numQuittance
  AND q.DATEECHE > SYSDATE;
";




                // =====================================================
                // 5. EXECUTION DE LA REQUETE ORACLE
                // =====================================================

                var rows = await _oracleService.ExecuteQueryAsync(
                    reqSql,
                    parameters
                );


                if (rows == null || !rows.Any())
                {
                    return NotFound(
                        GeneraleRetour.BuildNotFound(
                            detail: "Aucune police active ou aucun risque trouvé",
                            instance: HttpContext.Request.Path
                        )
                    );
                }


                SouscriptionRequest bodySoucription = new SouscriptionRequest
                {
                    code_compagnie = _paramAsaciData.codeCompagnie,
                    code_intermediaire = intermediaire.r_code_eAtci,
                    //code_intermediaire = "ASACI_ATLANTIQUE_1001",
                   // code_demandeur = "01M93H5REK7Y48TRHDGH57ZCV7",
                    code_demandeur = userEdition.r_code_eAtci, // -- PROD
                    taux_bns = bonusMalusValue.ToString("0.##", CultureInfo.InvariantCulture),
                };


                var caracteres = _param_app_settings.immatriculation.charactersToReplace ?? [];




                // Mapper les résultats (pagination déjà effectuée dans la requête SQL)
                //var results = rows.Select(row => new DemandeEditionRequest
                //{

                //    numero_police = row.ContainsKey("numero_police") ? row["numero_police"]?.ToString() : null,
                //    code_nature_attestation = row.ContainsKey("code_nature_attestation") ? row["code_nature_attestation"]?.ToString() : null,
                //    garantie = row.ContainsKey("garantie") ? row["garantie"]?.ToString() : null,
                //    categorie_socio_professionnelle = row.ContainsKey("categorie_socio_professionnelle") ? row["categorie_socio_professionnelle"]?.ToString() : null,
                //    nombre_annees_sans_sinistre = row.ContainsKey("nombre_annees_sans_sinistre") ? row["nombre_annees_sans_sinistre"]?.ToString() : null,
                //    charge_utile = row.ContainsKey("charge_utile") ? row["charge_utile"]?.ToString() : "NA",
                //    //   charge_utile =  "150",

                //    type_point_vente_compagnie = row.ContainsKey("type_point_vente_compagnie") ? row["type_point_vente_compagnie"]?.ToString() : null,
                //    code_point_vente_compagnie = row.ContainsKey("code_point_vente_compagnie") ? row["code_point_vente_compagnie"]?.ToString() : null,
                //    denomination_point_vente_compagnie = row.ContainsKey("denom_point_vente") ? row["denom_point_vente"]?.ToString() : null,
                //    contrat = row.ContainsKey("contrat") ? row["contrat"]?.ToString() : null,
                //    zone_circulation = row.ContainsKey("zone_circulation") ? row["zone_circulation"]?.ToString() : null,
                //    date_demande_edition = row.ContainsKey("date_demande_edition") ? row["date_demande_edition"]?.ToString() : null,
                //    date_souscription = row.ContainsKey("date_souscription") ? (row["date_souscription"]?.ToString()) : null,
                //    date_effet = row.ContainsKey("date_effet") ? (row["date_effet"]?.ToString()) : null,
                //    //  date_echeance = row.ContainsKey("date_echeance") ? (row["date_echeance"]?.ToString()) : null,

                //    //   date_echeance = row.ContainsKey("date_echeance") && DateTime.TryParse(row["date_echeance"]?.ToString(), out var dateEcheance) ? dateEcheance.AddDays(1).ToString("yyyy-MM-dd") : null,



                //    date_echeance = row.ContainsKey("date_echeance") && DateTime.TryParse(row["date_echeance"]?.ToString(), out var dateEcheance)
                //    ? (
                //    row.ContainsKey("date_effet")
                //    && DateTime.TryParse(row["date_effet"]?.ToString(), out var dateEffet)
                //    && dateEffet >= dateEcheance.AddMonths(1)
                //    ? dateEcheance.ToString("yyyy-MM-dd")
                //    : dateEcheance.AddDays(1).ToString("yyyy-MM-dd")
                //    ) : null,


                //    genre_vehicule = row.ContainsKey("genre_vehicule") ? row["genre_vehicule"]?.ToString() : "NA",
                //    numero_immatriculation = row.ContainsKey("numero_immatriculation") ? ReplaceString(row["numero_immatriculation"]?.ToString(), caracteres) : "NA",
                //    type_vehicule = row.ContainsKey("type_vehicule") ? row["type_vehicule"]?.ToString() : "NA",
                //    model_vehicule = row.ContainsKey("model_vehicule") ? row["model_vehicule"]?.ToString() : "NA",
                //    categorie_vehicule = row.ContainsKey("categorie_vehicule") ? row["categorie_vehicule"]?.ToString() : "NA",
                //    usage_vehicule = row.ContainsKey("usage_vehicule") ? row["usage_vehicule"]?.ToString() : "NA",
                //    source_energie = row.ContainsKey("source_energie") ? row["source_energie"]?.ToString() : "NA",
                //    marque_vehicule = row.ContainsKey("marque_vehicule") ? row["marque_vehicule"]?.ToString() : "NA",

                //    puissance_fiscale = row.ContainsKey("puissance_fiscale") ? row["puissance_fiscale"]?.ToString() : "NA",
                //    numero_chassis = row.ContainsKey("numero_chassis") ? row["numero_chassis"]?.ToString() : "NA",
                //    numero_moteur = row.ContainsKey("numero_moteur") ? row["numero_moteur"]?.ToString() : "NA",
                //    numero_carte_brune_physique = row.ContainsKey("numero_carte_brune_physique") ? row["numero_carte_brune_physique"]?.ToString() : "NA",
                //    numero_rccm = row.ContainsKey("numero_rccm") ? row["numero_rccm"]?.ToString() : "NA",
                //    cylindree = (row.ContainsKey("cylindree") ? (Convert.ToInt32(row["cylindree"] ?? 1) == 0 ? 1 : Convert.ToInt32(row["cylindree"])) : 1).ToString(),

                //    bureau_enregistreur = row.ContainsKey("bureau_enregistreur") ? row["bureau_enregistreur"]?.ToString() : "NA",

                //    nom_souscripteur = row.ContainsKey("nom_souscripteur") ? row["nom_souscripteur"]?.ToString() : "NA",
                //    type_souscripteur = row.ContainsKey("type_souscripteur") ? row["type_souscripteur"]?.ToString() : "NA",
                //    adresse_mail_souscripteur = row.ContainsKey("adresse_mail_souscripteur") ? row["adresse_mail_souscripteur"]?.ToString() : "NA",
                //    numero_telephone_souscripteur = row.ContainsKey("tel_souscripteur") ? row["tel_souscripteur"]?.ToString()?.Replace(" ", "") ?? "NA" : "NA",
                //    boite_postale_souscripteur = row.ContainsKey("boite_postale_souscripteur") ? row["boite_postale_souscripteur"]?.ToString() : "NA",

                //    nombre_place = row.ContainsKey("nombre_place") ? row["nombre_place"]?.ToString() : "NA",

                //    nom_assure = row.ContainsKey("nom_assure") ? row["nom_assure"]?.ToString() : "NA",
                //    type_assure = row.ContainsKey("type_assure") ? row["type_assure"]?.ToString() : "NA",
                //    adresse_mail_assure = row.ContainsKey("adresse_mail_assure") ? row["adresse_mail_assure"]?.ToString() : "NA",

                //    numero_telephone_assure = row.ContainsKey("tel_assure") ? row["tel_assure"]?.ToString()?.Replace(" ", "") ?? "NA" : "NA",

                //    profession_assure = row.ContainsKey("profession_assure") ? row["profession_assure"]?.ToString() : "NA",
                //    boite_postale_assure = row.ContainsKey("boite_postale_assure") ? row["boite_postale_assure"]?.ToString() : "NA",
                //    date_premiere_mise_en_circulation = row.ContainsKey("date_prem_mise_circ") ? row["date_prem_mise_circ"]?.ToString() : "NA",
                //    valeur_neuve = row.ContainsKey("valeur_neuve") ? row["valeur_neuve"]?.ToString() : "NA",
                //    valeur_venale = row.ContainsKey("valeur_venale") ? row["valeur_venale"]?.ToString() : "NA",
                //    montant_autres_garanties = row.ContainsKey("montant_autres_garanties") ? row["montant_autres_garanties"]?.ToString() : "NA",
                //    montant_prime_nette_total = row.ContainsKey("prime_nette_tot") ? row["prime_nette_tot"]?.ToString() : "NA",
                //    montant_accessoires = row.ContainsKey("montant_accessoires") ? row["montant_accessoires"]?.ToString() : "NA",
                //    montant_taxes = row.ContainsKey("montant_taxes") ? row["montant_taxes"]?.ToString() : "NA",
                //    montant_carte_brune = row.ContainsKey("montant_carte_brune") ? row["montant_carte_brune"]?.ToString() : "NA",
                //    fga = row.ContainsKey("fga") ? row["fga"]?.ToString() : "NA",
                //    //  rc = row.ContainsKey("rc") ? row["rc"]?.ToString() : null,

                //    //   var isDevelopment = _env.IsDevelopment();

                //    //   rc = row.ContainsKey("rc") ? row["rc"]?.ToString() : null,
                //    //   prime_rc = row.ContainsKey("rc") ? row["rc"]?.ToString() : "NA",

                //    //     rc = "129058",
                //    //  prime_rc = "129058",

                //    rc = row.ContainsKey("rc") && row["rc"] != null ? (Convert.ToInt32(row["rc"]) + (1000)).ToString() : "NA",
                //    prime_rc = row.ContainsKey("rc") && row["rc"] != null ? (Convert.ToInt32(row["rc"]) + (1000)).ToString() : "NA",



                //    montant_prime_ttc = row.ContainsKey("montant_prime_ttc") ? Convert.ToInt32(row["montant_prime_ttc"] ?? 0) : 0,
                //    poids_total_autorise_en_charge = row.ContainsKey("charge_utile") ? (Convert.ToInt32(row["charge_utile"] ?? 1) == 0 ? 1 : Convert.ToInt32(row["charge_utile"])) : 1
                //    //poids_total_autorise_en_charge = 150

                //}).ToList();


                var results = new List<DemandeEditionRequest>();

                foreach (var row in rows)
                {

                   
                    var matriculeRemorque = row.ContainsKey("MATRREMO") ? ReplaceString(row["MATRREMO"]?.ToString(), caracteres)?.Trim() : null;
                     
                    var dateEffetLocale = row.ContainsKey("date_effet") ? (row["date_effet"]?.ToString()) : null;
                    var dateEcheanceLocale = row.ContainsKey("date_echeance") ? (row["date_echeance"]?.ToString()) : null;

                    var montantPrimeTTC = row.ContainsKey("montant_prime_ttc") ? Convert.ToInt32(row["montant_prime_ttc"] ?? 0) : 0;

                    var montantRc = row.ContainsKey("rc") ? Convert.ToInt32(row["rc"] ?? 0) : 0;
                    montantRc += row.ContainsKey("reduction_cp") && row["reduction_cp"] != null ? Convert.ToInt32(row["reduction_cp"]) : 0;
                    montantRc += 1;

                  //  montantRc = 73462;

                    var montantRemorqueTTC = 0;

                    if (!string.IsNullOrWhiteSpace(matriculeRemorque))
                    {
                        montantRemorqueTTC = 2000;
                        montantPrimeTTC = montantPrimeTTC - montantRemorqueTTC;
                    }

                    var demande = new DemandeEditionRequest
                    {

                        contrat = row.ContainsKey("contrat") ? row["contrat"]?.ToString() : null,
                        numero_police = row.ContainsKey("numero_police") ? row["numero_police"]?.ToString() : null,
                        bureau_enregistreur = row.ContainsKey("bureau_enregistreur") ? row["bureau_enregistreur"]?.ToString() : "NA",


                        type_point_vente_compagnie = row.ContainsKey("type_point_vente_compagnie") ? row["type_point_vente_compagnie"]?.ToString() : null,
                        code_point_vente_compagnie = row.ContainsKey("code_point_vente_compagnie") ? row["code_point_vente_compagnie"]?.ToString() : null,
                        denomination_point_vente_compagnie = row.ContainsKey("denom_point_vente") ? row["denom_point_vente"]?.ToString() : null,


                        nom_souscripteur = row.ContainsKey("nom_souscripteur") ? row["nom_souscripteur"]?.ToString() : "NA",
                        type_souscripteur = row.ContainsKey("type_souscripteur") ? row["type_souscripteur"]?.ToString() : "NA",
                        adresse_mail_souscripteur = row.ContainsKey("adresse_mail_souscripteur") ? row["adresse_mail_souscripteur"]?.ToString() : "NA",
                        numero_telephone_souscripteur = row.ContainsKey("tel_souscripteur") ? row["tel_souscripteur"]?.ToString()?.Replace(" ", "") ?? "NA" : "NA",

                        boite_postale_souscripteur = row.ContainsKey("boite_postale_souscripteur") ? row["boite_postale_souscripteur"]?.ToString() : "NA",
                        numero_rccm = row.ContainsKey("numero_rccm") ? row["numero_rccm"]?.ToString() : "NA",


                        nom_assure = row.ContainsKey("nom_assure") ? row["nom_assure"]?.ToString() : "NA",
                        type_assure = row.ContainsKey("type_assure") ? row["type_assure"]?.ToString() : "NA",
                        adresse_mail_assure = row.ContainsKey("adresse_mail_assure") ? row["adresse_mail_assure"]?.ToString() : "NA",
                        numero_telephone_assure = row.ContainsKey("tel_assure") ? row["tel_assure"]?.ToString()?.Replace(" ", "") ?? "NA" : "NA",
                        profession_assure = row.ContainsKey("profession_assure") ? row["profession_assure"]?.ToString() : "NA",
                        boite_postale_assure = row.ContainsKey("boite_postale_assure") ? row["boite_postale_assure"]?.ToString() : "NA",



                        categorie_socio_professionnelle = row.ContainsKey("categorie_socio_professionnelle") ? row["categorie_socio_professionnelle"]?.ToString() : null,
                        nombre_annees_sans_sinistre = row.ContainsKey("nombre_annees_sans_sinistre") ? row["nombre_annees_sans_sinistre"]?.ToString() : null,

                        code_nature_attestation = row.ContainsKey("code_nature_attestation") ? row["code_nature_attestation"]?.ToString() : "NA",
                        charge_utile = row.ContainsKey("charge_utile") ? row["charge_utile"]?.ToString() : "NA",

                        zone_circulation = row.ContainsKey("zone_circulation") ? row["zone_circulation"]?.ToString() : null,
                        date_demande_edition = row.ContainsKey("date_demande_edition") ? row["date_demande_edition"]?.ToString() : null,
                        date_souscription = row.ContainsKey("date_souscription") ? (row["date_souscription"]?.ToString()) : null,

                        date_effet = dateEffetLocale,
                        date_echeance = dateEcheanceLocale,


                        genre_vehicule = row.ContainsKey("genre_vehicule") ? row["genre_vehicule"]?.ToString() : "NA",
                        numero_immatriculation = row.ContainsKey("numero_immatriculation") ? ReplaceString(row["numero_immatriculation"]?.ToString(), caracteres) : "NA",
                        type_vehicule = row.ContainsKey("type_vehicule") ? row["type_vehicule"]?.ToString() : "NA",
                        model_vehicule = row.ContainsKey("model_vehicule") ? row["model_vehicule"]?.ToString() : "NA",
                        categorie_vehicule = row.ContainsKey("categorie_vehicule") ? row["categorie_vehicule"]?.ToString() : "NA",
                        usage_vehicule = row.ContainsKey("usage_vehicule") ? row["usage_vehicule"]?.ToString() : "NA",
                        source_energie = row.ContainsKey("source_energie") ? row["source_energie"]?.ToString() : "NA",
                        marque_vehicule = row.ContainsKey("marque_vehicule") ? row["marque_vehicule"]?.ToString() : "NA",
                        puissance_fiscale = row.ContainsKey("puissance_fiscale") ? row["puissance_fiscale"]?.ToString() : "NA",
                        numero_chassis = row.ContainsKey("numero_chassis") ? row["numero_chassis"]?.ToString() : "NA",
                     //   numero_chassis = row.ContainsKey("numero_chassis") ? row["numero_chassis"]?.ToString()?.Replace("I", "L") ?? "NA": "NA",

                        numero_moteur = row.ContainsKey("numero_moteur") ? row["numero_moteur"]?.ToString() : "NA",
                        numero_carte_brune_physique = row.ContainsKey("numero_carte_brune_physique") ? row["numero_carte_brune_physique"]?.ToString() : "NA",
                        cylindree = (row.ContainsKey("cylindree") ? (Convert.ToInt32(row["cylindree"] ?? 1) == 0 ? 1 : Convert.ToInt32(row["cylindree"])) : 1).ToString(),
                        date_premiere_mise_en_circulation = row.ContainsKey("date_prem_mise_circ") ? row["date_prem_mise_circ"]?.ToString() : "NA",
                        valeur_neuve = row.ContainsKey("valeur_neuve") ? row["valeur_neuve"]?.ToString() : "NA",
                        valeur_venale = row.ContainsKey("valeur_venale") ? row["valeur_venale"]?.ToString() : "NA",
                        nombre_place = row.ContainsKey("nombre_place") ? row["nombre_place"]?.ToString() : "NA",

                        montant_autres_garanties = row.ContainsKey("montant_autres_garanties") ? row["montant_autres_garanties"]?.ToString() : "NA",
                        montant_prime_nette_total = row.ContainsKey("prime_nette_tot") ? row["prime_nette_tot"]?.ToString() : "NA",
                        montant_accessoires = row.ContainsKey("montant_accessoires") ? row["montant_accessoires"]?.ToString() : "NA",
                        montant_taxes = row.ContainsKey("montant_taxes") ? row["montant_taxes"]?.ToString() : "NA",
                        montant_carte_brune = row.ContainsKey("montant_carte_brune") ? row["montant_carte_brune"]?.ToString() : "NA",
                        fga = row.ContainsKey("fga") ? row["fga"]?.ToString() : "NA",
                        garantie = row.ContainsKey("garantie") ? row["garantie"]?.ToString() : null,


                        //   rc = row.ContainsKey("rc") ? row["rc"]?.ToString() : null,
                        //   prime_rc = row.ContainsKey("rc") ? row["rc"]?.ToString() : "NA",
                        //      rc = "66885",
                        //        prime_rc = "66885",


                      

                        rc = montantRc > 0 ? montantRc.ToString() : "NA",
                        prime_rc = montantRc > 0 ? montantRc.ToString() : "NA",

                        montant_prime_ttc = montantPrimeTTC,
                        poids_total_autorise_en_charge = row.ContainsKey("charge_utile") ? (Convert.ToInt32(row["charge_utile"] ?? 1) == 0 ? 1 : Convert.ToInt32(row["charge_utile"])) : 1

                    };



                    // Ajouter la première ligne
                    results.Add(demande);

                    // Vérifier si un véhicule remorqué existe


                    if (!string.IsNullOrWhiteSpace(matriculeRemorque))
                    {
                        // Dupliquer la demande pour le véhicule remorqué
                        var demandeRemorque = new DemandeEditionRequest
                        {
                            // Reprendre les informations communes
                            contrat = demande.contrat,
                            numero_police = demande.numero_police,
                            numero_immatriculation = !string.IsNullOrWhiteSpace(matriculeRemorque) ? ReplaceString(matriculeRemorque, caracteres) : "NA",

                            bureau_enregistreur = demande.bureau_enregistreur,
                            type_point_vente_compagnie = demande.type_point_vente_compagnie,
                            code_point_vente_compagnie = demande.code_point_vente_compagnie,
                            denomination_point_vente_compagnie = demande.denomination_point_vente_compagnie,

                            nom_souscripteur = demande.nom_souscripteur,
                            type_souscripteur = demande.type_souscripteur,
                            adresse_mail_souscripteur = demande.adresse_mail_souscripteur,
                            numero_telephone_souscripteur = demande.numero_telephone_souscripteur,
                            boite_postale_souscripteur = demande.boite_postale_souscripteur,
                            numero_rccm = demande.numero_rccm,


                            nom_assure = demande.nom_assure,
                            type_assure = demande.type_assure,
                            adresse_mail_assure = demande.adresse_mail_assure,
                            numero_telephone_assure = demande.numero_telephone_assure,
                            profession_assure = demande.profession_assure,
                            boite_postale_assure = demande.boite_postale_assure,
                            categorie_socio_professionnelle = demande.categorie_socio_professionnelle,
                            nombre_annees_sans_sinistre = demande.nombre_annees_sans_sinistre,

                            code_nature_attestation = demande.code_nature_attestation,

                            zone_circulation = demande.zone_circulation,
                            date_demande_edition = demande.date_demande_edition,
                            date_souscription = demande.date_souscription,
                            date_effet = demande.date_effet,
                            date_echeance = demande.date_echeance,
                            numero_chassis = row.ContainsKey("CHASREMO") ? row["CHASREMO"]?.ToString() : "NA",
                            marque_vehicule = row.ContainsKey("MARQREMO") ? row["MARQREMO"]?.ToString() : "NA",
                            source_energie = demande.source_energie,
                            puissance_fiscale = demande.puissance_fiscale,
                            cylindree = demande.cylindree,
                            type_vehicule = row.ContainsKey("type_vehicule_remo") ? row["type_vehicule_remo"]?.ToString() : "NA",
                            categorie_vehicule = demande.categorie_vehicule,
                            numero_carte_brune_physique = demande.numero_carte_brune_physique,
                            usage_vehicule = demande.usage_vehicule,
                            numero_moteur = demande.numero_moteur,
                            model_vehicule = row.ContainsKey("TYPEREMO") ? row["TYPEREMO"]?.ToString() : demande.model_vehicule,
                            charge_utile = row.ContainsKey("charge_utile_remo") ? row["charge_utile_remo"]?.ToString() : "NA",
                            poids_total_autorise_en_charge = row.ContainsKey("charge_utile_remo") ? (Convert.ToInt32(row["charge_utile_remo"] ?? 1) == 0 ? 1 : Convert.ToInt32(row["charge_utile_remo"])) : 1,



                            genre_vehicule = row.ContainsKey("genre_vehicule_remo") ? row["genre_vehicule_remo"]?.ToString() : "NA",
                            valeur_neuve = demande.valeur_neuve,
                            valeur_venale = demande.valeur_venale,
                            nombre_place = "1",

                            montant_autres_garanties = "0",
                            montant_prime_nette_total = "0",
                            montant_accessoires = "0",
                            montant_taxes = "0",
                            montant_carte_brune = "0",
                            fga = "0",
                            garantie = "0",

                            rc = "0",
                            prime_rc = "0",

                            montant_prime_ttc = montantRemorqueTTC,

                        };

                        results.Add(demandeRemorque);
                    }
                }



                bodySoucription.liste_demande = results;

                string idempotencyKey = Guid.NewGuid().ToString();

                string requestJson = JsonConvert.SerializeObject(bodySoucription);



                t_requete_edition req = new t_requete_edition
                {
                    r_user_editeur_id_fk = dataUser.r_id,
                    r_idempotency_key = idempotencyKey,
                    r_num_avenant = numAvenant,
                    r_num_quittance = numQuittance,
                    r_code_intermediaire = codeIntermediaire,
                    r_date_effet = dateEffetQuittance,
                    r_date_echeance = dateEcheanceQuittance,
                    r_date_souscription = DateTime.UtcNow,
                    r_num_police = numPolice,
                    r_request_json = requestJson,
                    r_statut_asaci = STATUT_SOUSCRIPTION.EN_ATTENTE
                };
                _dbContext.t_requete_edition.Add(req);
                _dbContext.SaveChanges();



                //var lignes = rows.Select(row => new t_requete_edition_ligne
                //{
                //    r_id_requete_edition_fk = req.r_id,

                //    r_payload = JsonConvert.SerializeObject(row),
                //    r_code_int_ge = row.ContainsKey("CODINTGE") ? row["CODINTGE"]?.ToString() : null,
                //    r_code_risque = row.ContainsKey("CODERISQ") ? row["CODERISQ"]?.ToString() : null,
                //    r_cat_risque = row.ContainsKey("CATERISQ") ? row["CATERISQ"]?.ToString() : null,
                //    r_code_genre_auto = row.ContainsKey("CODGENAU") ? row["CODGENAU"]?.ToString() : null,
                //    r_date_entr = row.ContainsKey("DATEENTR") && DateTime.TryParse(row["DATEENTR"]?.ToString(), out var dateEntr) ? dateEntr : null,
                //    r_nature_risque = 'V'.ToString(),
                //    r_nature_document = 'J'.ToString(),
                //    r_code_branche = "40",


                //    r_numero_immatriculation = row.ContainsKey("numero_immatriculation") ? ReplaceString(row["numero_immatriculation"]?.ToString(), caracteres) : "NA",
                //    r_num_chassi = row.ContainsKey("NUMECHAS") ? row["NUMECHAS"]?.ToString() : null,
                //    r_poids_vehi = row.ContainsKey("POIDVEHI") && decimal.TryParse(row["POIDVEHI"]?.ToString(), out var poidsVehi) ? poidsVehi : null,
                //    r_puis_vehi = row.ContainsKey("PUISVEHI") && decimal.TryParse(row["PUISVEHI"]?.ToString(), out var puisVehi) ? puisVehi : null,
                //    r_cylindre = row.ContainsKey("CYLIVEHI") && decimal.TryParse(row["CYLIVEHI"]?.ToString(), out var cylVehi) ? cylVehi : null,
                //    r_valeur_venale = row.ContainsKey("VALEVENA") && decimal.TryParse(row["VALEVENA"]?.ToString(), out var valeurVenale) ? valeurVenale : null,
                //    r_valeur_neuf = row.ContainsKey("VALENEUF") && decimal.TryParse(row["VALENEUF"]?.ToString(), out var valeurNeuve) ? valeurNeuve : null,
                //    r_code_usage = row.ContainsKey("CODUSAAU") ? row["CODUSAAU"]?.ToString() : null,

                //    r_type_permis = row.ContainsKey("CODTYPPE") ? row["CODTYPPE"]?.ToString() : null,
                //    r_num_permis = row.ContainsKey("NUMEPERM") ? row["NUMEPERM"]?.ToString() : null,
                //    r_lieu_permis = row.ContainsKey("LIEUPERM") ? row["LIEUPERM"]?.ToString() : null,
                //    r_date_del_permis = row.ContainsKey("DATDELPE") && DateTime.TryParse(row["DATDELPE"]?.ToString(), out var dateDelPermi) ? dateDelPermi : null,

                //    r_marque_vehi = row.ContainsKey("MARQVEHI") ? row["MARQVEHI"]?.ToString() : null,
                //    r_type_vehi = row.ContainsKey("TYPEVEHI") ? row["TYPEVEHI"]?.ToString() : null,
                //    r_type_moteur = row.ContainsKey("TYPEMOTE") ? row["TYPEMOTE"]?.ToString() : null,
                //    r_num_moteur = row.ContainsKey("NUMEMOTE") ? row["NUMEMOTE"]?.ToString() : null,
                //    r_nbre_place = row.ContainsKey("NOMBPLAC") && int.TryParse(row["NOMBPLAC"]?.ToString(), out var nbrePlace) ? nbrePlace : null,
                //    r_date_mec = row.ContainsKey("DATE_MEC") && DateTime.TryParse(row["DATE_MEC"]?.ToString(), out var dateMec) ? dateMec : null,


                //    r_code_cat_sp = row.ContainsKey("COCASOPR") ? row["COCASOPR"]?.ToString() : null,
                //    r_code_zone_tp = row.ContainsKey("CODZONTR") ? row["CODZONTR"]?.ToString() : null,
                //    r_code_zone = row.ContainsKey("CODEZONE") ? row["CODEZONE"]?.ToString() : null,


                //    r_chassi_remorque = row.ContainsKey("CHASREMO") ? row["CHASREMO"]?.ToString() : null,
                //    r_marque_remorque = row.ContainsKey("MARQREMO") ? row["MARQREMO"]?.ToString() : null,
                //    r_type_remorque = row.ContainsKey("TYPEREMO") ? row["TYPEREMO"]?.ToString() : null,
                //    r_mat_remorque = row.ContainsKey("MATRREMO") ? row["MATRREMO"]?.ToString() : null,
                //    r_annee_remorque = row.ContainsKey("ANNEREMO") ? row["ANNEREMO"]?.ToString() : null,
                //    r_chautire = row.ContainsKey("CHAUTIRE") ? row["CHAUTIRE"]?.ToString() : null,
                //    r_NUMATTRE = row.ContainsKey("NUMATTRE") ? row["NUMATTRE"]?.ToString() : null,

                //    r_code_assure = row.ContainsKey("CODEASSU") ? row["CODEASSU"]?.ToString() : null,
                //    r_nom_assure = row.ContainsKey("nom_assure") ? row["nom_assure"]?.ToString() : null,
                //    r_adresse_assure = row.ContainsKey("DATE_MEC") ? row["DATE_MEC"]?.ToString() : null,
                //    r_sexe_assure = row.ContainsKey("SEXERISQ") ? row["SEXERISQ"]?.ToString() : null,
                //    r_tel_assure = row.ContainsKey("tel_assure") ? row["tel_assure"]?.ToString() : null,
                //    r_mail_assure = row.ContainsKey("adresse_mail_assure") ? row["adresse_mail_assure"]?.ToString() : null,
                //    r_date_naiss_assure = row.ContainsKey("DATE_MEC") ? row["DATE_MEC"]?.ToString() : null,
                //    r_genre_assure = row.ContainsKey("GENRASSU") ? row["GENRASSU"]?.ToString() : null,
                //    r_code_profession = row.ContainsKey("CODEPROF") ? row["CODEPROF"]?.ToString() : null,
                //    r_rccm = row.ContainsKey("numero_rccm") ? row["numero_rccm"]?.ToString() : "NA"

                //}).ToList();

                var lignes = new List<t_requete_edition_ligne>();

                foreach (var row in rows)
                {
                    var ligne = new t_requete_edition_ligne
                    {
                        r_id_requete_edition_fk = req.r_id,

                        r_payload = JsonConvert.SerializeObject(row),
                        r_code_int_ge = row.ContainsKey("CODINTGE") ? row["CODINTGE"]?.ToString() : null,
                        r_code_risque = row.ContainsKey("CODERISQ") ? row["CODERISQ"]?.ToString() : null,
                        r_cat_risque = row.ContainsKey("CATERISQ") ? row["CATERISQ"]?.ToString() : null,
                        r_code_genre_auto = row.ContainsKey("CODGENAU") ? row["CODGENAU"]?.ToString() : null,

                        r_date_entr = row.ContainsKey("DATEENTR") &&   DateTime.TryParse(row["DATEENTR"]?.ToString(), out var dateEntr) ? dateEntr : null,

                        r_nature_risque = "V",
                        r_nature_document = "J",
                        r_code_branche = "40",

                        r_numero_immatriculation = row.ContainsKey("numero_immatriculation") ? ReplaceString(row["numero_immatriculation"]?.ToString(), caracteres) : "NA",
                        r_num_chassi = row.ContainsKey("NUMECHAS") ? row["NUMECHAS"]?.ToString() : null,
                        r_poids_vehi = row.ContainsKey("POIDVEHI") && decimal.TryParse(row["POIDVEHI"]?.ToString(), out var poidsVehi) ? poidsVehi : null,
                        r_puis_vehi = row.ContainsKey("PUISVEHI") && decimal.TryParse(row["PUISVEHI"]?.ToString(), out var puisVehi) ? puisVehi : null,
                        r_cylindre = row.ContainsKey("CYLIVEHI") && decimal.TryParse(row["CYLIVEHI"]?.ToString(), out var cylVehi) ? cylVehi : null,
                        r_valeur_venale = row.ContainsKey("VALEVENA") && decimal.TryParse(row["VALEVENA"]?.ToString(), out var valeurVenale) ? valeurVenale : null,
                        r_valeur_neuf = row.ContainsKey("VALENEUF") && decimal.TryParse(row["VALENEUF"]?.ToString(), out var valeurNeuve) ? valeurNeuve : null,
                        r_code_usage = row.ContainsKey("CODUSAAU") ? row["CODUSAAU"]?.ToString() : null,
                        r_type_permis = row.ContainsKey("CODTYPPE") ? row["CODTYPPE"]?.ToString() : null,
                        r_num_permis = row.ContainsKey("NUMEPERM") ? row["NUMEPERM"]?.ToString() : null,
                        r_lieu_permis = row.ContainsKey("LIEUPERM") ? row["LIEUPERM"]?.ToString() : null,
                        r_date_del_permis = row.ContainsKey("DATDELPE") && DateTime.TryParse(row["DATDELPE"]?.ToString(), out var dateDelPermi) ? dateDelPermi : null,

                        r_marque_vehi = row.ContainsKey("MARQVEHI") ? row["MARQVEHI"]?.ToString() : null,
                        r_type_vehi = row.ContainsKey("TYPEVEHI") ? row["TYPEVEHI"]?.ToString() : null,
                        r_type_moteur = row.ContainsKey("TYPEMOTE") ? row["TYPEMOTE"]?.ToString() : null,
                        r_num_moteur = row.ContainsKey("NUMEMOTE") ? row["NUMEMOTE"]?.ToString() : null,

                        r_nbre_place = row.ContainsKey("NOMBPLAC") && int.TryParse(row["NOMBPLAC"]?.ToString(), out var nbrePlace) ? nbrePlace : null,

                        r_date_mec = row.ContainsKey("DATE_MEC") && DateTime.TryParse(row["DATE_MEC"]?.ToString(), out var dateMec) ? dateMec : null,

                        r_code_cat_sp = row.ContainsKey("COCASOPR") ? row["COCASOPR"]?.ToString() : null,
                        r_code_zone_tp = row.ContainsKey("CODZONTR") ? row["CODZONTR"]?.ToString() : null,
                        r_code_zone = row.ContainsKey("CODEZONE") ? row["CODEZONE"]?.ToString() : null,

                        r_chassi_remorque = row.ContainsKey("CHASREMO") ? row["CHASREMO"]?.ToString() : null,
                        r_marque_remorque = row.ContainsKey("MARQREMO") ? row["MARQREMO"]?.ToString() : null,
                        r_type_remorque = row.ContainsKey("TYPEREMO") ? row["TYPEREMO"]?.ToString() : null,
                        r_mat_remorque = row.ContainsKey("MATRREMO") ? row["MATRREMO"]?.ToString() : null,

                        r_annee_remorque = row.ContainsKey("ANNEREMO") && DateTime.TryParse(row["ANNEREMO"]?.ToString(), out var anneeRemorque) ? anneeRemorque : null,


                        r_chautire = row.ContainsKey("CHAUTIRE") ? row["CHAUTIRE"]?.ToString() : null,
                        r_NUMATTRE = row.ContainsKey("NUMATTRE") ? row["NUMATTRE"]?.ToString() : null,

                        r_code_assure = row.ContainsKey("CODEASSU") ? row["CODEASSU"]?.ToString() : null,
                        r_nom_assure = row.ContainsKey("nom_assure") ? row["nom_assure"]?.ToString() : null,
                        r_adresse_assure = row.ContainsKey("DATE_MEC") ? row["DATE_MEC"]?.ToString() : null,
                        r_sexe_assure = row.ContainsKey("SEXERISQ") ? row["SEXERISQ"]?.ToString() : null,
                        r_tel_assure = row.ContainsKey("tel_assure") ? row["tel_assure"]?.ToString() : null,
                        r_mail_assure = row.ContainsKey("adresse_mail_assure") ? row["adresse_mail_assure"]?.ToString() : null,
                        r_date_naiss_assure = row.ContainsKey("DATE_MEC") ? row["DATE_MEC"]?.ToString() : null,
                        r_genre_assure = row.ContainsKey("GENRASSU") ? row["GENRASSU"]?.ToString() : null,
                        r_code_profession = row.ContainsKey("CODEPROF") ? row["CODEPROF"]?.ToString() : null,
                        r_rccm = row.ContainsKey("numero_rccm") ? row["numero_rccm"]?.ToString() : "NA"
                    };

                    // 1. Ajouter le véhicule principal
                    lignes.Add(ligne);

                    // 2. Vérifier si une remorque existe
                    var matrRemo = row.ContainsKey("MATRREMO") ? row["MATRREMO"]?.ToString()?.Trim() : null;

                    if (!string.IsNullOrWhiteSpace(matrRemo))
                    {
                        // 3. Créer une deuxième ligne pour la remorque
                        var ligneRemorque = new t_requete_edition_ligne
                        {
                            r_id_requete_edition_fk = req.r_id,

                            r_payload = JsonConvert.SerializeObject(row),

                            r_code_int_ge = ligne.r_code_int_ge,
                            r_code_risque = ligne.r_code_risque,
                            r_cat_risque = ligne.r_cat_risque,
                            r_code_genre_auto = row.ContainsKey("CODGENAUREMO") ? row["CODGENAUREMO"]?.ToString() : null,

                            r_date_entr = ligne.r_date_entr,

                            r_nature_risque = "R",
                            r_nature_document = ligne.r_nature_document,
                            r_code_branche = ligne.r_code_branche,

                            // Immatriculation de la remorque
                            r_numero_immatriculation = matrRemo,

                            // Informations techniques de la remorque
                            r_num_chassi = ligne.r_chassi_remorque,
                            r_marque_vehi = ligne.r_marque_remorque,
                            r_type_vehi = ligne.r_type_remorque,

                            r_chassi_remorque = ligne.r_chassi_remorque,
                            r_marque_remorque = ligne.r_marque_remorque,
                            r_type_remorque = ligne.r_type_remorque,
                            r_mat_remorque = ligne.r_mat_remorque,
                            r_annee_remorque = ligne.r_annee_remorque,
                            r_chautire = ligne.r_chautire,
                            r_NUMATTRE = ligne.r_NUMATTRE,

                            // Informations communes
                            r_code_assure = ligne.r_code_assure,
                            r_nom_assure = ligne.r_nom_assure,
                            r_adresse_assure = ligne.r_adresse_assure,
                            r_sexe_assure = ligne.r_sexe_assure,
                            r_tel_assure = ligne.r_tel_assure,
                            r_mail_assure = ligne.r_mail_assure,
                            r_date_naiss_assure = ligne.r_date_naiss_assure,
                            r_genre_assure = ligne.r_genre_assure,
                            r_code_profession = ligne.r_code_profession,
                            r_rccm = ligne.r_rccm,

                            r_code_cat_sp = ligne.r_code_cat_sp,
                            r_code_zone_tp = ligne.r_code_zone_tp,
                            r_code_zone = ligne.r_code_zone,

                            r_type_permis = ligne.r_type_permis,
                            r_num_permis = ligne.r_num_permis,
                            r_lieu_permis = ligne.r_lieu_permis,
                            r_date_del_permis = ligne.r_date_del_permis,

                            r_code_usage = ligne.r_code_usage,
                            r_type_moteur = ligne.r_type_moteur,
                            r_num_moteur = ligne.r_num_moteur,
                            r_nbre_place = 1,
                            r_date_mec = row.ContainsKey("ANNEREMO") && DateTime.TryParse(row["ANNEREMO"]?.ToString(), out var dateMecRemorque) ? dateMecRemorque : null,

                            r_poids_vehi = row.ContainsKey("CHAUTIRE") && decimal.TryParse(row["CHAUTIRE"]?.ToString(), out var chargeUtilieRemorque) ? chargeUtilieRemorque : null,

                            r_puis_vehi = ligne.r_puis_vehi,
                            r_cylindre = ligne.r_cylindre,
                            r_valeur_venale = ligne.r_valeur_venale,
                            r_valeur_neuf = ligne.r_valeur_neuf,
                          

                        };

                        lignes.Add(ligneRemorque);
                    }
                }

                //  Enregistrer les lignes associées à la requête
                _dbContext.t_requete_edition_ligne.AddRange(lignes);
                await _dbContext.SaveChangesAsync();

                var result = await _ServiceAsaci.CreerSouscriptionParSucourcheAsync(idempotencyKey, bodySoucription);

                if (result == null)
                {
                    req.r_statut_asaci = STATUT_SOUSCRIPTION.ERREUR_TRANSMISSION;
                    _dbContext.t_requete_edition.Update(req);

                    return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path, detail: "Aucune réponse reçue de API ASACI."));
                }

                if (!Tools.Tools.RetourIsSucces(result.status))
                {
                    req.r_statut_asaci = STATUT_SOUSCRIPTION.ERREUR_TRANSMISSION;
                    _dbContext.t_requete_edition.Update(req);

                    return StatusCode(result.status, GeneraleRetour.BuildProblemResponse(new GeneraleRetour { status = result.status, detail = result.detail }, instance: HttpContext.Request.Path));

                }

                var res_data = JsonConvert.DeserializeObject<LienDepotResponse>(result.data);

                if (res_data == null || res_data.statut != "0")
                {
                    req.r_statut_asaci = STATUT_SOUSCRIPTION.ERREUR_TRANSMISSION;
                    _dbContext.t_requete_edition.Update(req);
                    return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path, detail: "Réponse reçue de API ASACI invalide."));
                }


                req.r_requete_id = res_data.additional_information.request_id;
                req.r_statut_asaci = res_data.additional_information.status;
                req.r_lien_magic = res_data.infos[0].lien_pdf;
                req.r_date_expiration_lien_magic = DateTime.Parse(res_data.additional_information.magic_link_expires_at).ToLocalTime();
                _dbContext.t_requete_edition.Update(req);
                _dbContext.SaveChanges();


                var dt = new lienMagicResponse
                {
                    requestId = req.r_requete_id,
                    status = req.r_statut_asaci,
                    magicLien = req.r_lien_magic
                };


                return Ok(dt);


            }
            catch (OracleNetworkException ex)
            {
                _logger.LogError(ex, "[EndPoint {Route}] Oracle indisponible", descRoute);
                return StatusCode(503, GeneraleRetour.BuildProblemResponse(
                    new GeneraleRetour
                    {
                        status = 503,
                        detail = "Le service Oracle est temporairement indisponible. Veuillez réessayer dans quelques instants."
                    },
                    instance: HttpContext.Request.Path));
            }
            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {descRoute}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }

       
        [Authorize]
        [HttpGet("souscriptions/{requestId}/lien")]
        public async Task<IActionResult> RegenererLeLienMagic([FromRoute] string requestId)
        {
            string _desc_route = "Régenerer le lien magic";

            try
            {

                t_user dataUser = GetInfoUser();

                await _traceService.TraceActionAsync(TYPE_ACTION.REGENERER_LIEN_MAGIC, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Regenerer le lien magic requestId : {requestId}");


                var req = await _dbContext.t_requete_edition
                    .FirstOrDefaultAsync(r => r.r_requete_id == requestId);

                if (req == null)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Requête introuvable", instance: HttpContext.Request.Path));



                var result = await _ServiceAsaci.RegenererLienSouscriptionAsync(requestId);

                if (result == null)
                    return StatusCode(502, "Aucune réponse reçue de PPGateway.");


                if (!Tools.Tools.RetourIsSucces(result.status))
                    return StatusCode(result.status, GeneraleRetour.BuildProblemResponse(new GeneraleRetour { status = result.status, detail = result.detail }, instance: HttpContext.Request.Path));

                var res_data = JsonConvert.DeserializeObject<LienDepotResponse>(result.data);

                if (res_data == null || res_data.statut != "0")
                    return StatusCode(502, "Réponse de succès PPGateway invalide.");


                req.r_statut_asaci = res_data.additional_information.status;
                req.r_date_expiration_lien_magic = DateTime.Parse(res_data.additional_information.magic_link_expires_at).ToLocalTime();
                req.r_lien_magic = res_data.infos[0].lien_pdf;
                _dbContext.t_requete_edition.Update(req);
                _dbContext.SaveChanges();


                var dt = new lienMagicResponse
                {
                    requestId = req.r_requete_id,
                    status = req.r_statut_asaci,
                    magicLien = req.r_lien_magic
                };



                return Ok(dt);
            }

            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }


        [Authorize]
        [HttpGet("souscriptions/{requestId}")]
        public async Task<IActionResult> ConsulterLaDemande([FromRoute] string requestId)
        {
            string _desc_route = "Consulter la demande";

            try
            {

                t_user dataUser = GetInfoUser();

                await _traceService.TraceActionAsync(TYPE_ACTION.CONSULTER_DEMANDE_SOUCRIPTION, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Consulter la demande de souscription requestId : {requestId}");


                var req = await _dbContext.t_requete_edition
                    .FirstOrDefaultAsync(r => r.r_requete_id == requestId);

                if (req == null)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Requête introuvable", instance: HttpContext.Request.Path));



                var result = await _ServiceAsaci.ConsulterSouscriptionAsync(requestId);

                if (result == null)
                    return StatusCode(502, "Aucune réponse reçue de PPGateway.");


                if (!Tools.Tools.RetourIsSucces(result.status))
                    return StatusCode(result.status, GeneraleRetour.BuildProblemResponse(new GeneraleRetour { status = result.status, detail = result.detail }, instance: HttpContext.Request.Path));

                var res_data = JsonConvert.DeserializeObject<SuiviSouscriptionResponse>(result.data);

                if (res_data == null)
                    return StatusCode(502, "Réponse de succès PPGateway invalide.");

                req.r_statut_asaci = res_data.status;
                _dbContext.t_requete_edition.Update(req);


                return Ok(res_data);
            }

            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }


        [Authorize]
        [HttpGet("souscriptions/{requestId}/paiement")]
        public async Task<IActionResult> ObtenirLeLienDePaiement([FromRoute] string requestId)
        {
            string _desc_route = "Obtenir le lien de paiement";

            try
            {

                t_user dataUser = GetInfoUser();

                await _traceService.TraceActionAsync(TYPE_ACTION.OBTENIR_LIEN_PAIEMENT, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Obtenir le lien de paiement requestId : {requestId}");


                var req = await _dbContext.t_requete_edition
                    .FirstOrDefaultAsync(r => r.r_requete_id == requestId);

                if (req == null)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Requête introuvable", instance: HttpContext.Request.Path));



                var result = await _ServiceAsaci.OuvrirPaiementAsync(requestId);

                if (result == null)
                    return StatusCode(502, "Aucune réponse reçue de PPGateway.");


                if (!Tools.Tools.RetourIsSucces(result.status))
                    return StatusCode(result.status, GeneraleRetour.BuildProblemResponse(new GeneraleRetour { status = result.status, detail = result.detail }, instance: HttpContext.Request.Path));

                var res_data = JsonConvert.DeserializeObject<PaymentLinkResponse>(result.data);

                if (res_data == null)
                    return StatusCode(502, "Réponse de succès PPGateway invalide.");


                req.r_lien_paiement = res_data.payment_link;
                req.r_ref_paiement = res_data.payment_reference;
                req.r_montant_paiement = res_data.amount;
                _dbContext.t_requete_edition.Update(req);


                return Ok();
            }

            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }


        [Authorize]
        [HttpGet("souscriptions/{requestId}/statut")]
        public async Task<IActionResult> SuivreLeStatut([FromRoute] string requestId)
        {
            string _desc_route = "Suivre le statut de la demande";

            try
            {

                t_user dataUser = GetInfoUser();

                await _traceService.TraceActionAsync(TYPE_ACTION.STATUT_SOUSCRIPTION, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Suivre le statut de la souscription requestId : {requestId}");


                var req = await _dbContext.t_requete_edition
                    .FirstOrDefaultAsync(r => r.r_requete_id == requestId);

                if (req == null)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Requête introuvable", instance: HttpContext.Request.Path));



                var result = await _ServiceAsaci.SuivreStatutAsync(requestId);

                if (result == null)
                    return StatusCode(502, "Aucune réponse reçue de PPGateway.");


                if (!Tools.Tools.RetourIsSucces(result.status))
                    return StatusCode(result.status, GeneraleRetour.BuildProblemResponse(new GeneraleRetour { status = result.status, detail = result.detail }, instance: HttpContext.Request.Path));

                var res_data = JsonConvert.DeserializeObject<StatutDemandeResponseDto>(result.data);

                if (res_data == null)
                    return StatusCode(502, "Réponse de succès PPGateway invalide.");


                req.r_statut_asaci = res_data.status;
                _dbContext.t_requete_edition.Update(req);


                return Ok(res_data);
            }

            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }



        [Authorize]
        [HttpGet("souscriptions/{requestId}/attestations")]
        public async Task<IActionResult> ObtenirLesAttestations([FromRoute] string requestId)
        {
            string _desc_route = "Obtenir les attestations";

            try
            {

                t_user dataUser = GetInfoUser();

                await _traceService.TraceActionAsync(TYPE_ACTION.OBTENIR_LES_ATTESTATIONS, userId: dataUser.r_id, userEmail: dataUser.r_email, description: $"Obtenir les attestations de la demande requestId : {requestId}");


                var req = await _dbContext.t_requete_edition
                    .FirstOrDefaultAsync(r => r.r_requete_id == requestId);

                if (req == null)
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "Requête introuvable", instance: HttpContext.Request.Path));



                var result = await _ServiceAsaci.ListerAttestationsAsync(requestId);

                if (result == null)
                    return StatusCode(502, "Aucune réponse reçue de PPGateway.");


                if (!Tools.Tools.RetourIsSucces(result.status))
                    return StatusCode(result.status, GeneraleRetour.BuildProblemResponse(new GeneraleRetour { status = result.status, detail = result.detail }, instance: HttpContext.Request.Path));

                var res_data = JsonConvert.DeserializeObject<VerificationAttestationResponse>(result.data);

                if (res_data == null)
                    return StatusCode(502, "Réponse de succès PPGateway invalide.");

                if (res_data.available == true && res_data.certificate_count > 0)
                {
                    // Rechercher les lignes dans attestations dans la base de données locale

                    foreach (var certificate in res_data.certificates)
                    {
                        var d = await _dbContext.t_requete_edition_ligne
                     .FirstOrDefaultAsync(r => r.r_id_requete_edition_fk == req.r_id && r.r_numero_immatriculation == certificate.licence_plate);

                        if (!(d == null))
                        {
                            d.r_lien_attestation = certificate.download_link;
                            _dbContext.t_requete_edition_ligne.Update(d);

                            // Insérer dans Oracle ATTESTATION_RISQUE après mise à jour du lien
                            try
                            {
                                var insertQuery = @"
                                    INSERT INTO ORASSADM.ATTESTATION_RISQUE
                                    (
                                        CODEINTE,
                                        NUMEPOLI,
                                        NUMEAVEN,
                                        CODERISQ,
                                        NUMEATTE,
                                        DATEFFAT,
                                        DATECHAT,
                                        NATURISQ,
                                        CODTYPDO,
                                        CODEBRAN,
                                        CODGENAU,
                                        MARQVEHI,
                                        TYPEVEHI,
                                        NUMEIMMA,
                                        NUMECHAS,
                                        PUISVEHI,
                                        CODEASSU,
                                        PROPATTE,
                                        ADREATTE,
                                        CODEPROF,
                                        CREE_PAR,
                                        CREE__LE,
                                        IMPRATTE,
                                        ATT_A_IM,
                                        NATUATTE,
                                        ADRERISQ,
                                        CODEVILL,
                                        MAILATTE,
                                        TELEATTE,
                                        GENASSAT,
                                        STATDEMA,
                                        CODEOPER,
                                        LIEN_PDF,
                                        DATESOUS
                                    )
                                    VALUES
                                    (
                                        :CODEINTE,
                                        :NUMEPOLI,
                                        :NUMEAVEN,
                                        :CODERISQ,
                                        :NUMEATTE,
                                        :DATEFFAT,
                                        :DATECHAT,
                                        :NATURISQ,
                                        :CODTYPDO,
                                        :CODEBRAN,
                                        :CODGENAU,
                                        :MARQVEHI,
                                        :TYPEVEHI,
                                        :NUMEIMMA,
                                        :NUMECHAS,
                                        :PUISVEHI,
                                        :CODEASSU,
                                        :PROPATTE,
                                        :ADREATTE,
                                        :CODEPROF,
                                        :CREE_PAR,
                                        :CREE__LE,
                                        :IMPRATTE,
                                        :ATT_A_IM,
                                        :NATUATTE,
                                        :ADRERISQ,
                                        :CODEVILL,
                                        :MAILATTE,
                                        :TELEATTE,
                                        :GENASSAT,
                                        :STATDEMA,
                                        :CODEOPER,
                                        :LIEN_PDF,
                                        :DATESOUS
                                    )";

                                var parameters = new Dictionary<string, object>
                                {
                                    { "CODEINTE", 1 },
                                    { "NUMEPOLI", !string.IsNullOrEmpty(req.r_num_police) ? long.Parse(req.r_num_police) : (object)DBNull.Value },
                                    { "NUMEAVEN", !string.IsNullOrEmpty(req.r_num_avenant) ? long.Parse(req.r_num_avenant) : 0 },
                                    { "CODERISQ", 1001 },
                                    { "NUMEATTE", $"AT{DateTime.Now:yyyyMMddHHmmss}" },
                                    { "DATEFFAT", DateTime.Now },
                                    { "DATECHAT", DateTime.Now },
                                    { "NATURISQ", "V" },
                                    { "CODTYPDO", "AA" },
                                    { "CODEBRAN", 1 },
                                    { "CODGENAU", "01" },
                                    { "MARQVEHI", "UNKNOWN" },
                                    { "TYPEVEHI", "UNKNOWN" },
                                    { "NUMEIMMA", certificate.licence_plate ?? (object)DBNull.Value },
                                    { "NUMECHAS", "UNKNOWN" },
                                    { "PUISVEHI", 0 },
                                    { "CODEASSU", 123456 },
                                    { "PROPATTE", "UNKNOWN" },
                                    { "ADREATTE", "UNKNOWN" },
                                    { "CODEPROF", 100 },
                                    { "CREE_PAR", "APPLICATION" },
                                    { "CREE__LE", DateTime.Now },
                                    { "IMPRATTE", "N" },
                                    { "ATT_A_IM", "N" },
                                    { "NATUATTE", "V" },
                                    { "ADRERISQ", "UNKNOWN" },
                                    { "CODEVILL", 1 },
                                    { "MAILATTE", "contact@unknown.com" },
                                    { "TELEATTE", "0000000000" },
                                    { "GENASSAT", "PP" },
                                    { "STATDEMA", "VALIDE" },
                                    { "CODEOPER", "E" },
                                    { "LIEN_PDF", certificate.download_link ?? (object)DBNull.Value },
                                    { "DATESOUS", DateTime.Now }
                                };

                                int rowsAffected = await _oracleService.ExecuteNonQueryAsync(insertQuery, parameters);
                                _logger.LogInformation("Attestation insérée dans Oracle : {LicencePlate}. Lignes affectées: {Count}", certificate.licence_plate, rowsAffected);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Erreur lors de l'insertion de l'attestation dans Oracle pour {LicencePlate}", certificate.licence_plate);
                                // Continuer le traitement même si l'insertion Oracle échoue
                            }

                        }

                    }



                }

                req.r_statut_asaci = STATUT_SOUSCRIPTION.CLOTURE;
                _dbContext.t_requete_edition.Update(req);

                _dbContext.SaveChanges();

                return Ok(res_data.certificates);
            }

            catch (Exception ex)
            {
                _logger.LogError($"[EndPoint {_desc_route}] ===============================>{ex.Message}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path));
            }
        }

        [HttpGet("souscriptions/statut/sse/{requestId}")]
        public async Task GetStatutSoucriptionSse(string requestId)
        {
            var cancellationToken = HttpContext.RequestAborted;

            Response.ContentType = "text/event-stream";
            Response.Headers["Cache-Control"] = "no-cache";
            Response.Headers["Connection"] = "keep-alive";
            Response.Headers["X-Accel-Buffering"] = "no";

            // Vérifier que la demande existe
            var existe = await _dbContext.t_requete_edition
                .AsNoTracking()
                .AnyAsync(
                    x => x.r_requete_id == requestId,
                    cancellationToken
                );

            if (!existe)
            {
                Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            // Envoyer un événement SSE
            async Task SendEvent(string type, object data)
            {
                var json = JsonConvert.SerializeObject(data);

                await Response.WriteAsync(
                    $"event: {type}\n" +
                    $"data: {json}\n\n",
                    cancellationToken
                );

                await Response.Body.FlushAsync(cancellationToken);
            }

            string dernierStatut = null;

            try
            {
                // Première lecture immédiate, puis toutes les 2 secondes
                while (!cancellationToken.IsCancellationRequested)
                {
                    var statutActuel = await _dbContext.t_requete_edition
                        .AsNoTracking()
                        .Where(x => x.r_requete_id == requestId)
                        .Select(x => new
                        {
                            statut = x.r_statut_asaci,
                            responseJson = x.r_response_statut_json
                        })
                        .FirstOrDefaultAsync(cancellationToken);

                    // La demande a été supprimée
                    if (statutActuel == null)
                    {
                        await SendEvent("error", new
                        {
                            request_id = requestId,
                            message = "La demande est introuvable."
                        });

                        break;
                    }

                    // Envoyer uniquement si le statut a changé
                    if (!string.Equals(
                        dernierStatut,
                        statutActuel.statut,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        dernierStatut = statutActuel.statut;

                        var evenement = _statutService.ConstruireEvenement(requestId, statutActuel.statut, statutActuel.responseJson);

                        await SendEvent("status", evenement);

                        // Fermer uniquement pour les statuts finaux
                        if (_statutService.EstStatutFinal(statutActuel.statut))
                        {
                            await SendEvent("complete", evenement);
                            break;
                        }
                    }

                    await Task.Delay(
                        TimeSpan.FromSeconds(2),
                        cancellationToken
                    );
                }
            }
            catch (OperationCanceledException)
            {
                // Le client a fermé la connexion
            }
            catch (Exception ex)
            {
                // Journaliser l'erreur côté serveur
                // Ne pas exposer les détails techniques au client
                // Ajouter ici votre ILogger si disponible
            }
        }

        [Authorize]
        [RequireAnyScope(Scopes.administrateur)]
        [HttpGet("requetes-edition")]
        public async Task<IActionResult> ListRequeteEdition([FromQuery] int page = 1, [FromQuery] int limit = 20, [FromQuery] string? codeIntermediaire = null, [FromQuery] string? numPolice = null)
        {
            const string descRoute = "Lister les requêtes d'édition";

            try
            {
                var userConnecte = GetInfoUser();
                if (userConnecte == null)
                    return Unauthorized(GeneraleRetour.BuildUnauthorized(detail: "Utilisateur non authentifié", instance: HttpContext.Request.Path));

                var pagination = new PaginationParams(page, limit);

                var baseQuery = _dbContext.t_requete_edition.AsQueryable();


                // Filtre par code intermédiaire si fourni
                if (!string.IsNullOrWhiteSpace(codeIntermediaire))
                {
                    baseQuery = baseQuery.Where(x => x.r_code_intermediaire == codeIntermediaire.Trim());
                }

                // Filtre par numéro de police si fourni
                if (!string.IsNullOrWhiteSpace(numPolice))
                {
                    baseQuery = baseQuery.Where(x => x.r_num_police == numPolice.Trim());
                }

                var total = await baseQuery.CountAsync();

                var requetesDto = await baseQuery
                    .OrderByDescending(x => x.r_created_at)
                    .Skip((pagination.page - 1) * pagination.limit)
                    .Take(pagination.limit)
                    .ProjectTo<RequeteEditionResponseDto>(_mapper.ConfigurationProvider)
                    .ToListAsync();

                await _traceService.TraceActionAsync(TYPE_ACTION.CONSULTER_LISTE_POLICE, userId: userConnecte.r_id, userEmail: userConnecte.r_email, description: $"Consulter la liste des requêtes d'édition (page {page}, limit {limit})");

                return Ok(PaginatedResponse<RequeteEditionResponseDto>.Create(requetesDto, total, pagination.page, pagination.limit));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, descRoute);
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path, detail: ex.Message));
            }
        }

        [Authorize]
        [HttpPost("flotte/file/old")]
        public async Task<IActionResult> CreateVehiculeModeleTemplate([FromBody] searchPoliceDto body)
        {
            try
            {





                string reqSql = @"
SELECT 

     vr.NUMEIMMA AS ""numero_immatriculation"",
     vr.NUMECHAS AS ""numero_chassis"",
       vr.MARQVEHI AS ""marque_vehicule"",
        vr.TYPEVEHI AS ""model_vehicule"",
   NVL((
        SELECT MAX(md.CODEDEST) FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100 AND md.NOM_TABL = 'TYPE_VEHICULE'
          AND md.CODESOUR = vr.CODGENAU
    ), '') AS ""type_vehicule"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'GENRE_AUTO'
          AND md.CODESOUR = vr.CODGENAU
    ), '') AS ""genre_vehicule"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'GENRE_AUTO'
          AND md.CODESOUR = 'RM'
    ), '') AS ""genre_vehicule_remo"",

       NVL((
        SELECT MAX(md.CODEDEST) FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100 AND md.NOM_TABL = 'TYPE_VEHICULE'
          AND md.CODESOUR = 'RM'
    ), '') AS ""type_vehicule_remo"",



    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'CATEGORIE'
          AND md.CODESOUR = vr.CATERISQ
    ), '') AS ""categorie_vehicule"",
    
     NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'SOURCE_ENERGIE'
          AND md.CODESOUR = vr.TYPEMOTE
    ), '') AS ""source_energie"",


    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'USAGE_AUTO'
          AND md.CODESOUR = vr.CODUSAAU
    ), '') AS ""usage_vehicule"",

   
  vr.NOMBPLAC AS ""nombre_place"",
  vr.NUMEMOTE AS ""numero_moteur"",
NVL(vr.POIDVEHI, 0) AS ""charge_utile"",

  
    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'ZONE_TRANSPORT'
          AND md.CODESOUR = vr.CODZONTR
    ), 'NA') AS ""zone_circulation"",

    TO_CHAR(vr.DATE_MEC, 'YYYY-MM-DD') AS ""date_prem_mise_circ"",

    TO_CHAR(ROUND(NVL(vr.CAPRIS01, 0))) AS ""valeur_neuve"",

    TO_CHAR(ROUND(NVL(vr.CAPRIS02, 0))) AS ""valeur_venale"",

 NVL(vr.CYLIVEHI, 0) AS ""cylindree"",
    NVL(vr.PUISVEHI, 0) AS ""puissance_fiscale"",

  vr.CAPRIS01  as VALEVENA,
  vr.CAPRIS01  as VALENEUF,
  vr.CODZONTR,
 vr.CODTYPPE  ,
  vr.DATEENTR ,
  vr.DATE_MEC ,

  vr.CODEZONE 


FROM RISQUE vr
 where  vr.NUMEPOLI = :numPolice
AND  NVL(vr.AVENMODI, 0) = NVL(:numAvenant, 0)
AND  vr.CODEINTE = :codeIntermediaire
";

                var parameters = new Dictionary<string, object>
                {
                    { ":numPolice", body.numPolice.Trim() },
                    { ":numAvenant", body.numAvenant.Trim() },
                    { ":codeIntermediaire", body.codeIntermediaire.Trim() }
                };


                // =====================================================
                // 5. EXECUTION DE LA REQUETE ORACLE
                // =====================================================

                var rows = await _oracleService.ExecuteQueryAsync(reqSql, parameters);


                if (rows == null || !rows.Any())
                {
                    return NotFound(
                        GeneraleRetour.BuildNotFound(
                            detail: "Aucune police active ou aucun risque trouvé",
                            instance: HttpContext.Request.Path
                        )
                    );
                }


                // Créer un fichier Excel avec les en-têtes de colonnes du modèle
                using (var workbook = new ClosedXML.Excel.XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Modèle Véhicule");

                    // Ajouter les en-têtes
                    var headers = new[]
                    {
                        "Numéro d'immatriculation",
                        "Numéro de châssis",
                        "Marque",
                        "Modèle",
                        "Type de véhicule",
                        "Genre du véhicule",
                        "Catégorie du véhicule",
                        "Énergie",
                        "Usage",
                        "Ville de circulation",
                        "Puissance fiscale (CV)",
                        "Cylindrée (cm3)",
                        "Nombre de places",
                        "Poids à vide (tonnes)",
                        "Charge utile (tonnes)",
                        "PTAC (tonnes)",
                        "Date de première mise en circulation",
                        "Année de fabrication",
                        "Valeur à neuf",
                        "Valeur vénale",
                        "Équipé GPS",
                        "Avec remorque",
                        "Tracteur routier",
                        "Kilométrage",
                        "Nombre de cartes",
                        "Double commande",
                        "Tandem"
                    };


                    // Écrire les en-têtes dans la première ligne
                    for (int col = 1; col <= headers.Length; col++)
                    {
                        var cell = worksheet.Cell(1, col);

                        cell.Value = headers[col - 1];
                        cell.Style.Font.Bold = true;
                        cell.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.LightGray;
                    }


                    int excelRow = 2;

                    foreach (var row in rows)
                    {
                        worksheet.Cell(excelRow, 1).Value = row["numero_immatriculation"]?.ToString();
                        worksheet.Cell(excelRow, 2).Value = row["numero_chassis"]?.ToString();
                        worksheet.Cell(excelRow, 3).Value = row["marque_vehicule"]?.ToString();
                        worksheet.Cell(excelRow, 4).Value = row["model_vehicule"]?.ToString();
                        worksheet.Cell(excelRow, 5).Value = row["type_vehicule"]?.ToString();
                        worksheet.Cell(excelRow, 6).Value = row["genre_vehicule"]?.ToString();
                        worksheet.Cell(excelRow, 7).Value = row["categorie_vehicule"]?.ToString();

                        worksheet.Cell(excelRow, 8).Value = row["source_energie"]?.ToString();
                        worksheet.Cell(excelRow, 9).Value = row["usage_vehicule"]?.ToString();
                        worksheet.Cell(excelRow, 10).Value = row["zone_circulation"]?.ToString();


                        worksheet.Cell(excelRow, 11).Value = row["puissance_fiscale"]?.ToString() ?? "0";
                        worksheet.Cell(excelRow, 12).Value = row["cylindree"]?.ToString() ?? "0";
                        worksheet.Cell(excelRow, 13).Value = row["nombre_place"]?.ToString() ?? "0";


                        worksheet.Cell(excelRow, 14).Value = 0; // Poids à vide
                        worksheet.Cell(excelRow, 15).Value = row["charge_utile"]?.ToString() ?? "0";
                        worksheet.Cell(excelRow, 16).Value = row["charge_utile"]?.ToString() ?? "0"; // PTAC

                        worksheet.Cell(excelRow, 17).Value = row["date_prem_mise_circ"]?.ToString();
                        worksheet.Cell(excelRow, 18).Value = ""; // Année fabrication

                        worksheet.Cell(excelRow, 19).Value = row["valeur_neuve"]?.ToString() ?? "0";
                        worksheet.Cell(excelRow, 20).Value = row["valeur_venale"]?.ToString() ?? "0";

                        // Informations complémentaires
                        worksheet.Cell(excelRow, 21).Value = "";  // EquipeGPS
                        worksheet.Cell(excelRow, 22).Value = ""; // AvecRemorque
                        worksheet.Cell(excelRow, 23).Value = ""; // TracteurRoutier
                        worksheet.Cell(excelRow, 24).Value = ""; // Kilometrage
                        worksheet.Cell(excelRow, 25).Value = ""; // NombreCartes
                        worksheet.Cell(excelRow, 26).Value = ""; // DoubleCommande
                        worksheet.Cell(excelRow, 27).Value = ""; // Tandem


                        excelRow++;
                    }


                    // Ajuster la largeur des colonnes
                    worksheet.Columns().AdjustToContents();

                    // Sauvegarder le fichier
                    var fileName = $"Modele_Vehicule_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    var uploadPath = Path.Combine(GetWebRoot(), "uploads", "modeles-vehicules");

                    // Créer le dossier s'il n'existe pas
                    if (!Directory.Exists(uploadPath))
                    {
                        Directory.CreateDirectory(uploadPath);
                    }

                    var filePath = Path.Combine(uploadPath, fileName);

                    // Sauvegarder le fichier
                    workbook.SaveAs(filePath);

                    // Générer l'URL de téléchargement
                    var scheme = HttpContext.Request.Scheme;
                    var host = HttpContext.Request.Host;
                    var downloadUrl = $"{scheme}://{host}/api/ask/vehicule-modele/download-file/{fileName}";

                    _logger.LogInformation($"Modèle de véhicule créé : {fileName} - Lien : {downloadUrl}");

                    return Ok(new FileDownloadLinkDto
                    {
                        Success = true,
                        FileName = fileName,
                        DownloadUrl = downloadUrl,
                        Message = $"Fichier modèle généré avec succès ({rows.Count} véhicule(s))",
                        CreatedAt = DateTime.Now
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du modèle de véhicule");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path, detail: ex.Message));
            }
        }



        [Authorize]
        [HttpPost("flotte/file")]
        public async Task<IActionResult> CreateVehiculeModeleTemplateByQuittance([FromBody] souscriptionDto body)
        {
            try
            {



                // =====================================================
                // 2. RECHERCHE DE L'INTERMEDIAIRE
                // =====================================================

                string numQuittance = body.numQuittance.Trim();
                string sqlQuittance = @"SELECT q.NUMEQUIT, q.NUMEPOLI,q.NUMEAVEN, q.CODEINTE FROM QUITTANCE q WHERE q.NUMEQUIT = :numQuittance AND q.CODTYPQU = 'C'";

                var parametreQuittance = new Dictionary<string, object>
                {
                    { ":numQuittance", numQuittance }
                };

                var rowsQuittance = await _oracleService.ExecuteQueryAsync(sqlQuittance, parametreQuittance);

                if (rowsQuittance == null || !rowsQuittance.Any())
                {
                    return NotFound(GeneraleRetour.BuildNotFound(detail: "La police est introuvable dans le système métier.", instance: HttpContext.Request.Path));
                }

                var rowQuittance = rowsQuittance.First();


                if (rowQuittance.ContainsKey("NUMEQUIT") &&
                    int.TryParse(rowQuittance["NUMEQUIT"]?.ToString(), out int numEquit) &&
                    numEquit < 0)
                {
                    return Conflict(GeneraleRetour.BuildConflict(
                        detail: "La police n'est pas encore validée, veuillez la valider dans l'outil métier.",
                        instance: HttpContext.Request.Path
                    ));
                }


                string codeIntermediaire = rowQuittance["CODEINTE"]?.ToString();
                string numPolice = rowQuittance["NUMEPOLI"]?.ToString();
                string numAvenant = rowQuittance["NUMEAVEN"]?.ToString();



                string reqSql = @"
SELECT 

     vr.NUMEIMMA AS ""numero_immatriculation"",
     vr.NUMECHAS AS ""numero_chassis"",
       vr.MARQVEHI AS ""marque_vehicule"",
        vr.TYPEVEHI AS ""model_vehicule"",
   NVL((
        SELECT MAX(md.CODEDEST) FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100 AND md.NOM_TABL = 'TYPE_VEHICULE'
          AND md.CODESOUR = vr.CODGENAU
    ), '') AS ""type_vehicule"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'GENRE_AUTO'
          AND md.CODESOUR = vr.CODGENAU
    ), '') AS ""genre_vehicule"",

    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'GENRE_AUTO'
          AND md.CODESOUR = 'RM'
    ), '') AS ""genre_vehicule_remo"",

       NVL((
        SELECT MAX(md.CODEDEST) FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100 AND md.NOM_TABL = 'TYPE_VEHICULE'
          AND md.CODESOUR = 'RM'
    ), '') AS ""type_vehicule_remo"",



    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'CATEGORIE'
          AND md.CODESOUR = vr.CATERISQ
    ), '') AS ""categorie_vehicule"",
    
     NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'SOURCE_ENERGIE'
          AND md.CODESOUR = vr.TYPEMOTE
    ), '') AS ""source_energie"",


    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'USAGE_AUTO'
          AND md.CODESOUR = vr.CODUSAAU
    ), '') AS ""usage_vehicule"",

   
  vr.NOMBPLAC AS ""nombre_place"",
  vr.NUMEMOTE AS ""numero_moteur"",
NVL(vr.POIDVEHI, 0) AS ""charge_utile"",

  
    NVL((
        SELECT MAX(md.CODEDEST)
        FROM EDI_MATRICE md
        WHERE md.CODE_EDI = 100
          AND md.NOM_TABL = 'ZONE_TRANSPORT'
          AND md.CODESOUR = vr.CODZONTR
    ), 'NA') AS ""zone_circulation"",

    TO_CHAR(vr.DATE_MEC, 'YYYY-MM-DD') AS ""date_prem_mise_circ"",

    TO_CHAR(ROUND(NVL(vr.CAPRIS01, 0))) AS ""valeur_neuve"",

    TO_CHAR(ROUND(NVL(vr.CAPRIS02, 0))) AS ""valeur_venale"",

 NVL(vr.CYLIVEHI, 0) AS ""cylindree"",
    NVL(vr.PUISVEHI, 0) AS ""puissance_fiscale"",

  vr.CAPRIS01  as VALEVENA,
  vr.CAPRIS01  as VALENEUF,
  vr.CODZONTR,
 vr.CODTYPPE  ,
  vr.DATEENTR ,
  vr.DATE_MEC ,

  vr.CODEZONE 


FROM RISQUE vr
 where  vr.NUMEPOLI = :numPolice
AND  NVL(vr.AVENMODI, 0) = NVL(:numAvenant, 0)
AND  vr.CODEINTE = :codeIntermediaire
";

                var parameters = new Dictionary<string, object>
                {
                    { ":numPolice", numPolice },
                    { ":numAvenant", numAvenant },
                    { ":codeIntermediaire", codeIntermediaire }
                };


                // =====================================================
                // 5. EXECUTION DE LA REQUETE ORACLE
                // =====================================================

                var rows = await _oracleService.ExecuteQueryAsync(reqSql, parameters);


                if (rows == null || !rows.Any())
                {
                    return NotFound(
                        GeneraleRetour.BuildNotFound(
                            detail: "Aucune police active ou aucun risque trouvé",
                            instance: HttpContext.Request.Path
                        )
                    );
                }


                // Créer un fichier Excel avec les en-têtes de colonnes du modèle
                using (var workbook = new ClosedXML.Excel.XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Modèle Véhicule");

                    // Ajouter les en-têtes
                    var headers = new[]
                    {
                        "Numéro d'immatriculation",
                        "Numéro de châssis",
                        "Marque",
                        "Modèle",
                        "Type de véhicule",
                        "Genre du véhicule",
                        "Catégorie du véhicule",
                        "Énergie",
                        "Usage",
                        "Ville de circulation",
                        "Puissance fiscale (CV)",
                        "Cylindrée (cm3)",
                        "Nombre de places",
                        "Poids à vide (tonnes)",
                        "Charge utile (tonnes)",
                        "PTAC (tonnes)",
                        "Date de première mise en circulation",
                        "Année de fabrication",
                        "Valeur à neuf",
                        "Valeur vénale",
                        "Équipé GPS",
                        "Avec remorque",
                        "Tracteur routier",
                        "Kilométrage",
                        "Nombre de cartes",
                        "Double commande",
                        "Tandem"
                    };


                    // Écrire les en-têtes dans la première ligne
                    for (int col = 1; col <= headers.Length; col++)
                    {
                        var cell = worksheet.Cell(1, col);

                        cell.Value = headers[col - 1];
                        cell.Style.Font.Bold = true;
                        cell.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.LightGray;
                    }


                    int excelRow = 2;

                    foreach (var row in rows)
                    {
                        worksheet.Cell(excelRow, 1).Value = row["numero_immatriculation"]?.ToString();
                        worksheet.Cell(excelRow, 2).Value = row["numero_chassis"]?.ToString();
                        worksheet.Cell(excelRow, 3).Value = row["marque_vehicule"]?.ToString();
                        worksheet.Cell(excelRow, 4).Value = row["model_vehicule"]?.ToString();
                        worksheet.Cell(excelRow, 5).Value = row["type_vehicule"]?.ToString();
                        worksheet.Cell(excelRow, 6).Value = row["genre_vehicule"]?.ToString();
                        worksheet.Cell(excelRow, 7).Value = row["categorie_vehicule"]?.ToString();

                        worksheet.Cell(excelRow, 8).Value = row["source_energie"]?.ToString();
                        worksheet.Cell(excelRow, 9).Value = row["usage_vehicule"]?.ToString();
                        //worksheet.Cell(excelRow, 10).Value = row["zone_circulation"]?.ToString();
                        worksheet.Cell(excelRow, 10).Value = "ABJ";


                        worksheet.Cell(excelRow, 11).Value = row["puissance_fiscale"]?.ToString() ?? "0";
                        worksheet.Cell(excelRow, 12).Value = row["cylindree"]?.ToString() ?? "0";
                        worksheet.Cell(excelRow, 13).Value = row["nombre_place"]?.ToString() ?? "0";


                        worksheet.Cell(excelRow, 14).Value = 0; // Poids à vide
                        worksheet.Cell(excelRow, 15).Value = row["charge_utile"]?.ToString() ?? "0";
                        worksheet.Cell(excelRow, 16).Value = row["charge_utile"]?.ToString() ?? "0"; // PTAC

                        worksheet.Cell(excelRow, 17).Value = row["date_prem_mise_circ"]?.ToString();
                        worksheet.Cell(excelRow, 18).Value = ""; // Année fabrication

                        worksheet.Cell(excelRow, 19).Value = row["valeur_neuve"]?.ToString() ?? "0";
                        worksheet.Cell(excelRow, 20).Value = row["valeur_venale"]?.ToString() ?? "0";

                        // Informations complémentaires
                        worksheet.Cell(excelRow, 21).Value = "";  // EquipeGPS
                        worksheet.Cell(excelRow, 22).Value = ""; // AvecRemorque
                        worksheet.Cell(excelRow, 23).Value = ""; // TracteurRoutier
                        worksheet.Cell(excelRow, 24).Value = ""; // Kilometrage
                        worksheet.Cell(excelRow, 25).Value = ""; // NombreCartes
                        worksheet.Cell(excelRow, 26).Value = ""; // DoubleCommande
                        worksheet.Cell(excelRow, 27).Value = ""; // Tandem


                        excelRow++;
                    }


                    // Ajuster la largeur des colonnes
                    worksheet.Columns().AdjustToContents();

                    // Sauvegarder le fichier
                    var fileName = $"Modele_Vehicule_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    var uploadPath = Path.Combine(GetWebRoot(), "uploads", "modeles-vehicules");

                    // Créer le dossier s'il n'existe pas
                    if (!Directory.Exists(uploadPath))
                    {
                        Directory.CreateDirectory(uploadPath);
                    }

                    var filePath = Path.Combine(uploadPath, fileName);

                    // Sauvegarder le fichier
                    workbook.SaveAs(filePath);

                    // Générer l'URL de téléchargement
                    var scheme = HttpContext.Request.Scheme;
                    var host = HttpContext.Request.Host;
                    var downloadUrl = $"{scheme}://{host}/api/ask/vehicule-modele/download-file/{fileName}";

                    _logger.LogInformation($"Modèle de véhicule créé : {fileName} - Lien : {downloadUrl}");

                    return Ok(new FileDownloadLinkDto
                    {
                        Success = true,
                        FileName = fileName,
                        DownloadUrl = downloadUrl,
                        Message = $"Fichier modèle généré avec succès ({rows.Count} véhicule(s))",
                        CreatedAt = DateTime.Now
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du modèle de véhicule");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(instance: HttpContext.Request.Path, detail: ex.Message));
            }
        }










        [NonAction]
        private async Task<bool> HasAccessToJob(t_job jobRec, t_user user)
        {


            if (!User.HasScope(Scopes.administrateur))
            {

                if (User.HasScope(Scopes.responsable_reseau)) // Voir pour tout les utilisateurs sauf les administrateurs
                {
                    return (jobRec.r_user.r_type != TYPE_UTILISATEUR.ADMINISTRATEUR) || (jobRec.r_user_id_fk != null && jobRec.r_user_id_fk == user.r_id);
                }
                else if (User.HasScope(Scopes.bureau_direct)) // Voir pour tout les utilisateurs de son bureau et pour lui meme
                {
                    return (jobRec.r_user.r_site.r_id == user.r_site_id_fk) || (jobRec.r_user_id_fk != null && jobRec.r_user_id_fk == user.r_id);
                }
                else if (User.HasScope(Scopes.responsable_intermediaire)) // Voir pour tout les utilisateurs de son bureau et pour lui meme
                {
                    return ((jobRec.r_user.r_site.r_id == user.r_site_id_fk) || (jobRec.r_user_id_fk != null && jobRec.r_user_id_fk == user.r_id));
                }
                else // Voir uniquement pour lui meme
                {
                    return ((jobRec.r_user_id_fk != null && jobRec.r_user_id_fk == user.r_id));
                }

            }


            return true;
        }


        [NonAction]
        public static string SqlReplace(string expression, params string[] caracteres)
        {
            string resultat = $"TRIM({expression})";

            foreach (var caractere in caracteres)
            {
                var caractereSql = caractere.Replace("'", "''");
                resultat = $"REPLACE({resultat}, '{caractereSql}', '')";
            }

            return resultat;
        }


        public static string ReplaceString(string expression, params string[] caracteres)
        {
            if (string.IsNullOrWhiteSpace(expression))
                return string.Empty;

            string resultat = expression.Trim();

            foreach (var caractere in caracteres)
            {
                if (!string.IsNullOrEmpty(caractere))
                {
                    resultat = resultat.Replace(caractere, "");
                }
            }

            return resultat;
        }

        [Authorize]
        [HttpGet("vehicule-modele/download-template")]
        public IActionResult TelechargerModeleVehicule()
        {
            try
            {
                // Créer un fichier Excel avec les en-têtes de colonnes du modèle
                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Modèle Véhicule");

                    // Ajouter les en-têtes
                    var headers = new[]
                    {
                        "Numéro d'immatriculation",
                        "Numéro de châssis",
                        "Marque",
                        "Modèle",
                        "Type de véhicule",
                        "Genre du véhicule",
                        "Catégorie du véhicule",
                        "Énergie",
                        "Usage",
                        "Ville de circulation",
                        "Puissance fiscale (CV)",
                        "Cylindrée (cm3)",
                        "Nombre de places",
                        "Poids à vide (tonnes)",
                        "Charge utile (tonnes)",
                        "PTAC (tonnes)",
                        "Date de première mise en circulation",
                        "Année de fabrication",
                        "Valeur à neuf",
                        "Valeur vénale",
                        "Équipé GPS",
                        "Avec remorque",
                        "Tracteur routier",
                        "Kilométrage",
                        "Nombre de cartes",
                        "Double commande",
                        "Tandem"
                    };

                    // Écrire les en-têtes dans la première ligne
                    for (int col = 1; col <= headers.Length; col++)
                    {
                        var cell = worksheet.Cell(1, col);
                        cell.Value = headers[col - 1];
                        cell.Style.Font.Bold = true;
                        cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                    }

                    // Ajouter quelques lignes vides pour l'exemple
                    for (int row = 2; row <= 11; row++)
                    {
                        for (int col = 1; col <= headers.Length; col++)
                        {
                            worksheet.Cell(row, col).Value = "";
                        }
                    }

                    // Ajuster la largeur des colonnes
                    worksheet.Columns().AdjustToContents();

                    // Sauvegarder le fichier
                    var fileName = $"Modele_Vehicule_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
                    var uploadPath = Path.Combine(GetWebRoot(), "uploads", "modeles-vehicules");

                    // Créer le dossier s'il n'existe pas
                    if (!Directory.Exists(uploadPath))
                    {
                        Directory.CreateDirectory(uploadPath);
                    }

                    var filePath = Path.Combine(uploadPath, fileName);

                    // Sauvegarder le fichier
                    workbook.SaveAs(filePath);

                    // Générer l'URL de téléchargement
                    var scheme = HttpContext.Request.Scheme;
                    var host = HttpContext.Request.Host;
                    var downloadUrl = $"{scheme}://{host}/api/ask/vehicule-modele/download-file/{fileName}";

                    _logger.LogInformation($"Modèle de véhicule créé : {fileName} - Lien : {downloadUrl}");

                    return Ok(new FileDownloadLinkDto
                    {
                        Success = true,
                        FileName = fileName,
                        DownloadUrl = downloadUrl,
                        Message = "Fichier modèle généré avec succès",
                        CreatedAt = DateTime.Now
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création du modèle de véhicule");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(
                    instance: HttpContext.Request.Path,
                    detail: $"Erreur lors de la création du fichier : {ex.Message}"));
            }
        }

        [HttpGet("vehicule-modele/download-file/{fileName}")]
        public IActionResult TelechargerFichierModeleVehicule(string fileName)
        {
            try
            {
                // Valider le nom de fichier pour éviter les accès non autorisés
                if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains("..") || fileName.Contains("/") || fileName.Contains("\\"))
                {
                    return BadRequest(GeneraleRetour.BuildBadRequest(
                        detail: "Nom de fichier invalide",
                        instance: HttpContext.Request.Path));
                }

                var uploadPath = Path.Combine(GetWebRoot(), "uploads", "modeles-vehicules");
                var filePath = Path.Combine(uploadPath, fileName);

                // Vérifier que le fichier est bien dans le répertoire autorisé
                var fullPath = Path.GetFullPath(filePath);
                var fullUploadPath = Path.GetFullPath(uploadPath);

                if (!fullPath.StartsWith(fullUploadPath, StringComparison.OrdinalIgnoreCase))
                {
                    return Forbid();
                }

                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound(GeneraleRetour.BuildBadRequest(
                        detail: "Fichier non trouvé",
                        instance: HttpContext.Request.Path));
                }

                _logger.LogInformation($"Téléchargement du fichier : {fileName}");

                var stream = System.IO.File.OpenRead(filePath);
                return File(stream,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors du téléchargement du fichier : {fileName}");
                return StatusCode(500, GeneraleRetour.BuildProblemResponse500(
                    instance: HttpContext.Request.Path,
                    detail: $"Erreur lors du téléchargement : {ex.Message}"));
            }
        }
    }

}