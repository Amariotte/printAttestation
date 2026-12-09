using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using print_attestation.Dtos.AsaciDto.Request;
using print_attestation.Dtos.AsaciGatewayStockDto.Request;
using print_attestation.Dtos.General;


namespace print_attestation.Services
{
    public class ServiceAsaciStockCertificate
    {
        // Constantes des opérations
        private static class AsaciStockOperations
        {
            public const string Obtenir_Jeton = "OBTENIR_JETON_STOCK";
            public const string Changement_Assure = "CHANGEMENT_ASSURE";
            public const string Modification = "MODIFICATION";
            public const string Changement_Immatriculation = "CHANGEMENT_IMMATRICULATION";
            public const string Incorporation_Vehicules = "INCORPORATION_VEHICULES";
            public const string Suspension = "SUSPENSION";
            public const string Remise_En_Vigueur = "REMISE_EN_VIGUEUR";
        }

        // Constantes HTTP
        private static class HttpMethods
        {
            public const string MethodGet = "GET";
            public const string MethodPost = "POST";
        }

        // Constantes de messages
        private static class ErrorMessages
        {
            public const string CertificateReferenceNotFound = "La référence du certificat est obligatoire.";
            public const string SystemError = "Erreur Système, Veuillez contacter l'administrateur";
            public const string InvalidCredentials = "Identifiants invalides pour l'API Core ASACI";
        }

        private readonly ParamAsaci _paramData;
        private readonly ILogger<ServiceAsaciStockCertificate> _logger;
        private readonly HttpClient _client;
        private readonly AsaciLoggingService _asaciLogger;

        public ServiceAsaciStockCertificate(
            HttpClient client,
            IOptions<ParamAsaci> paramData,
            ILogger<ServiceAsaciStockCertificate> logger,
            AsaciLoggingService asaciLogger = null)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _paramData = paramData?.Value ?? throw new ArgumentNullException(nameof(paramData));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _asaciLogger = asaciLogger;
        }

        /// <summary>
        /// Obtient un jeton Bearer pour l'API Core ASACI.
        /// POST /auth/tokens
        /// </summary>
        /// <param name="username">Identifiant utilisateur (Super Producteur ou Producteur)</param>
        /// <param name="password">Mot de passe</param>
        /// <param name="cancellationToken">Token d'annulation</param>
        /// <returns>Réponse contenant le jeton Bearer</returns>
        public Task<GeneraleRetour> ObtenirJetonAsync(string username, string password, CancellationToken cancellationToken = default)
        {
            var service = new GeneraleRetour();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                service.status = 400;
                service.title = "Identifiants manquants";
                service.detail = "Le nom d'utilisateur et le mot de passe sont obligatoires.";
                return Task.FromResult(service);
            }

            var body = new
            {
                username = username,
                password = password
            };

            return EnvoyerRequeteAsync(HttpMethod.Post, "/auth/tokens", AsaciStockOperations.Obtenir_Jeton, body, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Changement d'assuré sur une attestation du stock.
        /// POST /certificates/{reference}/insured-change
        /// </summary>
        public Task<GeneraleRetour> ChangementAssureAsync(string certificateReference, insuredChangeDto body, string token, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(certificateReference))
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Référence manquante", detail = ErrorMessages.CertificateReferenceNotFound });

            if (body == null)
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Données manquantes", detail = "Les données du changement d'assuré sont obligatoires." });

            if (string.IsNullOrWhiteSpace(token))
                return Task.FromResult(new GeneraleRetour { status = 401, title = "Accès non autorisé", detail = "Le jeton d'authentification est obligatoire." });



            var jsonSettings = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };

            string json = JsonConvert.SerializeObject(body, jsonSettings);



            string endpoint = $"/certificates/{Uri.EscapeDataString(certificateReference)}/insured-change";
            return EnvoyerRequeteAsync(HttpMethod.Post, endpoint, AsaciStockOperations.Changement_Assure, json, token: token, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Modification sur une attestation du stock.
        /// POST /certificates/{reference}/amendment
        /// </summary>
        public Task<GeneraleRetour> ModificationAsync(string certificateReference, amendmentDto body, string token, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(certificateReference))
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Référence manquante", detail = ErrorMessages.CertificateReferenceNotFound });

            if (body == null)
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Données manquantes", detail = "Les données de la modification sont obligatoires." });

            if (string.IsNullOrWhiteSpace(token))
                return Task.FromResult(new GeneraleRetour { status = 401, title = "Accès non autorisé", detail = "Le jeton d'authentification est obligatoire." });


            var jsonSettings = new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            };

            string json = JsonConvert.SerializeObject(body, jsonSettings);

            string endpoint = $"/certificates/{Uri.EscapeDataString(certificateReference)}/amendment";
            return EnvoyerRequeteAsync(HttpMethod.Post, endpoint, AsaciStockOperations.Modification, json, token: token, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Changement d'immatriculation sur une attestation du stock.
        /// POST /certificates/{reference}/licence-plate-change
        /// </summary>
        public Task<GeneraleRetour> ChangementImmatriculationAsync(string certificateReference, licencePlateChangeDto body, string token, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(certificateReference))
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Référence manquante", detail = ErrorMessages.CertificateReferenceNotFound });

            if (body == null)
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Données manquantes", detail = "Les données du changement d'immatriculation sont obligatoires." });

            if (string.IsNullOrWhiteSpace(token))
                return Task.FromResult(new GeneraleRetour { status = 401, title = "Accès non autorisé", detail = "Le jeton d'authentification est obligatoire." });

            string endpoint = $"/certificates/{Uri.EscapeDataString(certificateReference)}/licence-plate-change";
            return EnvoyerRequeteAsync(HttpMethod.Post, endpoint, AsaciStockOperations.Changement_Immatriculation, body, token: token, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Incorporation de véhicules sur une attestation du stock.
        /// POST /certificates/{reference}/vehicle-incorporation
        /// </summary>
        public Task<GeneraleRetour> IncorporationVehiculesAsync(string certificateReference, JObject donnees, string token, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(certificateReference))
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Référence manquante", detail = ErrorMessages.CertificateReferenceNotFound });

            if (donnees == null)
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Données manquantes", detail = "Les données d'incorporation de véhicules sont obligatoires." });

            if (string.IsNullOrWhiteSpace(token))
                return Task.FromResult(new GeneraleRetour { status = 401, title = "Accès non autorisé", detail = "Le jeton d'authentification est obligatoire." });

            string endpoint = $"/certificates/{Uri.EscapeDataString(certificateReference)}/vehicle-incorporation";
            return EnvoyerRequeteAsync(HttpMethod.Post, endpoint, AsaciStockOperations.Incorporation_Vehicules, donnees, token: token, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Suspension d'une attestation du stock.
        /// POST /certificates/{reference}/suspend
        /// </summary>
        public Task<GeneraleRetour> SuspensionAsync(string certificateReference, JObject donnees, string token, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(certificateReference))
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Référence manquante", detail = ErrorMessages.CertificateReferenceNotFound });

            if (donnees == null)
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Données manquantes", detail = "Les données de suspension sont obligatoires." });

            if (string.IsNullOrWhiteSpace(token))
                return Task.FromResult(new GeneraleRetour { status = 401, title = "Accès non autorisé", detail = "Le jeton d'authentification est obligatoire." });

            string endpoint = $"/certificates/{Uri.EscapeDataString(certificateReference)}/suspend";
            return EnvoyerRequeteAsync(HttpMethod.Post, endpoint, AsaciStockOperations.Suspension, donnees, token: token, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Remise en vigueur d'une attestation du stock.
        /// POST /certificates/{reference}/reinstate
        /// </summary>
        public Task<GeneraleRetour> RemiseEnVigueurAsync(string certificateReference, reinstateDto donnees, string token, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(certificateReference))
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Référence manquante", detail = ErrorMessages.CertificateReferenceNotFound });

            if (donnees == null)
                return Task.FromResult(new GeneraleRetour { status = 400, title = "Données manquantes", detail = "Les données de remise en vigueur sont obligatoires." });

            if (string.IsNullOrWhiteSpace(token))
                return Task.FromResult(new GeneraleRetour { status = 401, title = "Accès non autorisé", detail = "Le jeton d'authentification est obligatoire." });

            string endpoint = $"/certificates/{Uri.EscapeDataString(certificateReference)}/reinstate";
            return EnvoyerRequeteAsync(HttpMethod.Post, endpoint, AsaciStockOperations.Remise_En_Vigueur, donnees, token: token, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Envoie une requête HTTP async à l'API Core ASACI.
        /// </summary>
        private async Task<GeneraleRetour> EnvoyerRequeteAsync(HttpMethod method, string endpoint, string typeOperation, object body = null, string token = null, CancellationToken cancellationToken = default)
        {
            var service = new GeneraleRetour();

            try
            {
                // Déterminer l'URL de base. Par défaut, utiliser urlGateway en tant que fallback
                // Idéalement, utiliser urlCore si disponible
                string baseUrl = GetApiBaseUrl();
                string url = $"{baseUrl.TrimEnd('/')}{endpoint.TrimStart('/')}";

                // Log de la requête
                string bodyContent = body != null ? JsonConvert.SerializeObject(body) : null;
                _logger.LogInformation($"[ASACI STOCK REQUEST] Method: {method.Method} | URL: {url}");
                if (!string.IsNullOrWhiteSpace(bodyContent))
                {
                    _logger.LogInformation($"[ASACI STOCK REQUEST BODY] {bodyContent}");
                }

                using var request = new HttpRequestMessage(method, url);

                // Ajouter le Bearer token
                if (!string.IsNullOrWhiteSpace(token))
                {
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                }
                else
                {
                    // Si pas de token fourni (cas de ObtenirJeton par exemple)
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _paramData.token ?? "");
                }

                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                if (body != null)
                {
                    request.Content = new StringContent(
                        bodyContent,
                        Encoding.UTF8,
                        "application/json");
                }

                using var response = await _client.SendAsync(request, cancellationToken);
                {
                    string content = await response.Content.ReadAsStringAsync(cancellationToken);

                    // Log de la réponse
                    _logger.LogInformation($"[ASACI STOCK RESPONSE] Status Code: {(int)response.StatusCode} | URL: {url}");
                    _logger.LogInformation($"[ASACI STOCK RESPONSE BODY] {content}");

                    service.status = (int)response.StatusCode;

                    switch (service.status)
                    {
                        case 200:
                        case 201:
                            try
                            {
                                var json = JObject.Parse(content);
                                service.title = "Succès";
                                service.detail = "La requête a été traitée avec succès.";
                                service.data = content;
                            }
                            catch (JsonException)
                            {
                                service.title = "Réponse invalide";
                                service.detail = "Le format de la réponse ASACI Core est invalide.";
                            }
                            break;

                        case 400:
                            service.title = "Requête invalide";
                            TryExtractApiError(content, out string erreur400);
                            service.detail = !string.IsNullOrWhiteSpace(erreur400)
                                ? erreur400
                                : "Les paramètres transmis sont invalides.";
                            break;

                        case 401:
                            service.title = "Accès non autorisé";
                            service.detail = "Votre authentification auprès d'ASACI Core a échoué.";
                            break;

                        case 403:
                            service.title = "Accès interdit";
                            service.detail = "Vous n'êtes pas autorisé à effectuer cette opération.";
                            break;

                        case 404:
                            service.title = "Ressource introuvable";
                            service.detail = "Le certificat ou la ressource demandée n'existe pas.";
                            break;

                        case 422:
                            service.title = "Erreur de validation";
                            TryExtractApiError(content, out string erreur422);
                            service.detail = !string.IsNullOrWhiteSpace(erreur422)
                                ? erreur422
                                : "Les données fournies ne sont pas valides.";
                            break;

                        case 429:
                            service.title = "Trop de requêtes";
                            service.detail = "Veuillez patienter avant de renouveler votre demande.";
                            break;

                        case 500:
                        case 502:
                        case 503:
                            service.title = "Erreur serveur ASACI";
                            service.detail = "Le serveur rencontre actuellement un problème.";
                            break;

                        default:
                            service.title = "Erreur API ASACI Core";
                            TryExtractApiError(content, out string erreur);
                            service.detail = !string.IsNullOrWhiteSpace(erreur)
                                ? erreur
                                : "Une erreur inattendue est survenue.";
                            break;
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        _logger.LogWarning(
                            "Erreur ASACI Core : {Endpoint} - {StatusCode} - {Content}",
                            endpoint,
                            service.status,
                            content);
                    }

                    return service;
                }
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex, "Timeout ASACI Core : {Endpoint}", endpoint);

                service.status = 504;
                service.title = "Gateway Timeout";
                service.detail = "Le serveur ASACI Core ne répond pas dans le délai imparti.";
                return service;
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Erreur communication ASACI Core : {Endpoint}", endpoint);

                service.status = 502;
                service.title = "Erreur de communication";
                service.detail = "Impossible de communiquer avec le serveur ASACI Core.";
                return service;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur inattendue ASACI Core : {Endpoint}", endpoint);

                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ErrorMessages.SystemError;
                return service;
            }
        }

        /// <summary>
        /// Détermine l'URL de base pour l'API Core ASACI.
        /// </summary>
        private string GetApiBaseUrl()
        {
            // Utiliser urlCore si disponible, sinon fallback sur urlGateway ou constante par défaut
            if (!string.IsNullOrWhiteSpace(_paramData.urlCore))
            {
                return _paramData.urlCore;
            }

            if (!string.IsNullOrWhiteSpace(_paramData.urlGateway))
            {
                // Remplacer ppgatewayv3 par ppcorev3 si nécessaire
                return _paramData.urlGateway.Replace("ppgatewayv3", "ppcorev3");
            }

            return "https://ppcorev3.asacitech.com/api/v1";
        }

        /// <summary>
        /// Tente d'extraire un message d'erreur de la réponse JSON.
        /// </summary>
        private bool TryExtractApiError(string jsonContent, out string errorMessage)
        {
            errorMessage = null;

            if (string.IsNullOrWhiteSpace(jsonContent))
                return false;

            try
            {
                var json = JObject.Parse(jsonContent);

                // Essayer plusieurs formats de réponse d'erreur
                errorMessage = json["detail"]?.ToString()
                    ?? json["message"]?.ToString()
                    ?? json["error"]?.ToString()
                    ?? json["errors"]?.FirstOrDefault()?["detail"]?.ToString();

                return !string.IsNullOrWhiteSpace(errorMessage);
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}
