using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using print_attestation.Dtos.AsaciDto.Request;
using print_attestation.Dtos.AsaciDto.Response;
using print_attestation.Dtos.General;


namespace print_attestation.Services
{
    public class ServiceAsaci
    {

        private readonly ParamAsaci _paramData;
        private readonly ILogger<ServiceAsaci> _logger;
        private static readonly HttpClient _client = new HttpClient();

        public ServiceAsaci(IOptions<ParamAsaci> paramData, ILogger<ServiceAsaci> logger)
        {
            _paramData = paramData.Value;
            _logger = logger; 
        }

        public async Task<GeneraleRetour> printCedeao(string numAttestation)
        {
            try
            {

                string url = _paramData.urlCedeao.Replace("{numAttestation}", numAttestation);

                // Forcer TLS 1.2
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                // Handler avec acceptation temporaire des certificats non valides (test uniquement)
                var handler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
                };

                using var client = new HttpClient(handler);
                HttpResponseMessage response = await client.GetAsync(url);
                string responseBody = await response.Content.ReadAsStringAsync();

                _logger.LogInformation($"Status Code: {(int)response.StatusCode}, Response Body: {responseBody}");

                GeneraleRetour service = new GeneraleRetour();

                switch (response.StatusCode)
                {

                    case System.Net.HttpStatusCode.OK:
                        
                        var sucessResponse = JsonConvert.DeserializeObject<dynamic>(responseBody);

                        var _body = new
                        {
                            base64 = sucessResponse.data.printed_certificate,
                            urlDownload = sucessResponse.data.certificate.download_link,
                            reference = sucessResponse.data.reference,
                        };

                        service.data = JsonConvert.SerializeObject(_body);
                        service.status = 200;

                        _logger.LogInformation($"Attestation trouvée avec succès: {numAttestation}");
                        return service;


                    case System.Net.HttpStatusCode.NotFound:
                        // Gérer le cas d'une erreur 404 avec réponse JSON

                    try
                    {
                        var errorResponse = JsonConvert.DeserializeObject<dynamic>(responseBody);
                        if (errorResponse?.errors != null && errorResponse.errors.Count > 0)
                        {
                            var firstError = errorResponse.errors[0];
                            service.status = (int)(firstError.status ?? 404);
                            service.title = firstError.title?.ToString() ?? "Record not found!";
                            service.detail = firstError.detail?.ToString() ?? "L'attestation digitale n'a pas encore été générée ou le numéro d'attestation n'est pas correct.";
                        }
                        else
                        {
                            service.status = 404;
                            service.title = "Record not found!";
                            service.detail = "L'attestation digitale n'a pas encore été générée ou le numéro d'attestation n'est pas correct.";
                        }
                    }
                    catch
                    {
                        service.status = 404;
                        service.title = "Record not found!";
                        service.detail = "L'attestation digitale n'a pas encore été générée ou le numéro d'attestation n'est pas correct.";
                    }

                    _logger.LogWarning($"Attestation non trouvée: {numAttestation} - {service.detail}");
                    return service;

              
                    default:
                        service.status = 500;
                        service.detail = "Erreur Système, Veuillez contacter l'administrateur";
                        break;
                }

                _logger.LogInformation("Résultat lors de l'envoi de l'edition de la CEDEAO " + service.detail);
                return service;
            }
            catch (Exception e)
            {
                _logger.LogError("Exception lors de l'envoi de l'edition de la CEDEAO " + e.Message);
                GeneraleRetour service = new GeneraleRetour
                {
                    status = 500,
                    detail = "Erreur Systeme, Veuillez contacter l'administrateur",
                };
                return service;
            }
        }




        public async Task<GeneraleRetour> CreerSouscriptionParSucourcheAsync(string idempotencyKey, SouscriptionRequest request)
        {
            var service = new GeneraleRetour();

            try
            {
                string url = $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/old";

                // Création de la requête HTTP
                using (var httpRequest = new HttpRequestMessage(
                    HttpMethod.Post, url))
                {
                    httpRequest.Headers.Authorization = new AuthenticationHeaderValue( "Bearer", _paramData.token);
                    httpRequest.Headers.Add( "Idempotency-Key", idempotencyKey);
                    httpRequest.Headers.Accept.Add( new MediaTypeWithQualityHeaderValue("application/json") );

                    httpRequest.Content = new StringContent(JsonConvert.SerializeObject(request),Encoding.UTF8, "application/json"
      
                        );

                    // Envoi de la requête
                    using (var response = await _client.SendAsync(httpRequest))
                    {
                        var content = await response.Content.ReadAsStringAsync();

                        service.status = (int)response.StatusCode;


                        switch (service.status)
                        {
                            // Accès non autorisé
                            case 401:
                                service.title = "Accès non autorisé";
                                service.detail = "Vous n'êtes pas autorisé à effectuer cette opération";
                                break;

                            // Erreur de validation
                            case 422:
                                service.title = "Erreur de validation";
                                TryExtractApiError(content, out string erreur422);
                                service.detail = !string.IsNullOrWhiteSpace(erreur422) ? erreur422: "Les données transmises sont invalides.";
                                break;

                            // Succès
                            case 200:
                            case 201:
                                service.data = content;
                                service.title = "Souscription envoyée avec succès";
                                service.detail = "La demande a été transmise à ASACI.";
                                break;

                            // Autres statuts
                            default:
                                if (TryExtractApiError(content, out string erreur))
                                {
                                    service.title = "Erreur API ASACI";
                                    service.detail = erreur;
                                }
                                else
                                {
                                    service.title = "Erreur API ASACI";
                                    service.detail =
                                        "Une erreur inattendue est survenue lors du traitement " +
                                        "de votre demande. Veuillez réessayer ultérieurement.";
                                }

                                _logger.LogError(
                                    "Erreur API ASACI : {StatusCode} - {Content}",
                                    service.status,
                                    content);
                                break;
                        }

                        return service;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError( ex,"Erreur lors de la création de la souscription.");

                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ex.Message;

                return service;
            }
        }



        public async Task<GeneraleRetour> ListerLesAttestations(string requestId)
        {
            var service = new GeneraleRetour();

            try
            {
                string url = $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}/attestations";

                // Création de la requête HTTP
                using (var httpRequest = new HttpRequestMessage(
                    HttpMethod.Get, url))
                {
                    httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _paramData.token);
                    httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                        );

                    // Envoi de la requête
                    using (var response = await _client.SendAsync(httpRequest))
                    {
                        var content = await response.Content.ReadAsStringAsync();

                        service.status = (int)response.StatusCode;


                        switch (service.status)
                        {
                            // Accès non autorisé
                            case 401:
                                service.title = "Accès non autorisé";
                                service.detail = "Vous n'êtes pas autorisé à effectuer cette opération";
                                break;

                            // Erreur de validation
                            case 422:
                                service.title = "Erreur de validation";
                                TryExtractApiError(content, out string erreur422);
                                service.detail = !string.IsNullOrWhiteSpace(erreur422) ? erreur422 : "Les données transmises sont invalides.";
                                break;

                            // Succès
                            case 200:
                            case 201:
                                service.data = content;
                                service.title = "Liste des attestations";
                                service.detail = "La liste des attestations.";
                                break;

                            // Autres statuts
                            default:
                                if (TryExtractApiError(content, out string erreur))
                                {
                                    service.title = "Erreur API ASACI";
                                    service.detail = erreur;
                                }
                                else
                                {
                                    service.title = "Erreur API ASACI";
                                    service.detail =
                                        "Une erreur inattendue est survenue lors du traitement " +
                                        "de votre demande. Veuillez réessayer ultérieurement.";
                                }

                                _logger.LogError(
                                    "Erreur API ASACI : {StatusCode} - {Content}",
                                    service.status,
                                    content);
                                break;
                        }

                        return service;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la création de la souscription.");

                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ex.Message;

                return service;
            }
        }














        private bool TryExtractApiError(string content, out string message)
        {
            message = null;

            if (string.IsNullOrWhiteSpace(content))
                return false;

            try
            {
                JObject json = JObject.Parse(content);

                // 1. Récupération des erreurs dans errors[]
                JArray errors = json["errors"] as JArray;

                if (errors != null && errors.Count > 0)
                {
                    var details = errors
                        .Select(e => e["detail"]?.ToString())
                        .Where(d => !string.IsNullOrWhiteSpace(d))
                        .ToList();

                    if (details.Any())
                    {
                        message = string.Join(" | ", details);
                        return true;
                    }
                }

                // 2. Récupération du champ detail
                message = json["detail"]?.ToString();

                if (!string.IsNullOrWhiteSpace(message))
                    return true;

                // 3. Récupération du champ message
                message = json["message"]?.ToString();

                if (!string.IsNullOrWhiteSpace(message))
                    return true;

                // 4. Récupération du champ title
                message = json["title"]?.ToString();

                if (!string.IsNullOrWhiteSpace(message))
                    return true;
            }
            catch (JsonException)
            {
                // Réponse non JSON
            }

            message = null;
            return false;
        }

        public async Task<GeneraleRetour> ConsulterSouscriptionAsync(string requestId)
        {
            var service = new GeneraleRetour();

            try
            {
                if (string.IsNullOrWhiteSpace(requestId))
                {
                    service.status = 400;
                    service.title = "Paramètre invalide";
                    service.detail = "L'identifiant de la demande est obligatoire.";
                    return service;
                }

                string url = $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}";

                using var httpRequest = new HttpRequestMessage( HttpMethod.Get, url);

                httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue( "Bearer",  _paramData.token);

                httpRequest.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

                _logger.LogInformation( "Consultation de la demande ASACI : {RequestId}",requestId);

                using HttpResponseMessage response =await _client.SendAsync(httpRequest);

                string responseBody =await response.Content.ReadAsStringAsync();

                service.status = (int)response.StatusCode;
                service.data = responseBody;

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Demande API ASACI consultée avec succès : {RequestId}",
                        requestId);

                    return service;
                }

                // Traitement des erreurs retournées par API ASACI
                try
                {

                    if (!response.IsSuccessStatusCode)
                    {
                        service.title = "Erreur de validation";
                        var resultat = JsonConvert.DeserializeObject<GeneraleRetourErreurAsaci>(responseBody);
                        service.detail = resultat?.errors != null  ? string.Join(" | ",resultat.errors.Select(e => e.detail))  : "Les données de la souscription sont invalides.";
                        _logger.LogWarning( "Erreur validation API ASACI : {Content}", service.detail );
                        return service;
                    }

                        service.title = "Retour de la demande consultée";
                        service.data = responseBody;
                }
                catch
                {
                    service.title = "Erreur API ASACI";
                    service.detail = responseBody;
                }

                _logger.LogWarning(
                    "Erreur consultation PPGateway : {RequestId} - {Detail}",
                    requestId,
                    service.detail);

                return service;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(ex,
                    "Timeout consultation demande PPGateway");

                service.status = 504;
                service.title = "Gateway Timeout";
                service.detail = "Le serveur PPGateway ne répond pas.";

                return service;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Erreur consultation demande PPGateway");

                service.status = 500;
                service.title = "Erreur système";
                service.detail = "Impossible de consulter la demande.";

                return service;
            }
        }



        public async Task<GeneraleRetour> RegenererLienSouscriptionAsync(string requestId)
        {
            var service = new GeneraleRetour();

            try
            {
                if (string.IsNullOrWhiteSpace(requestId))
                {
                    service.status = 400;
                    service.title = "Identifiant manquant";
                    service.detail = "Le requestId de demande est obligatoire.";
                    return service;
                }

                string url = $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}/lien";

                using (var request = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue( "Bearer",  _paramData.token);

                    request.Headers.Accept.Add(
                        new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json")
                    );

                    using (var response = await _client.SendAsync(request))
                    {
                        string responseBody = await response.Content.ReadAsStringAsync();

                        service.status = (int)response.StatusCode;

                        // Vérification du statut métier PPGateway
                        try
                        {
                            var json = Newtonsoft.Json.Linq.JObject.Parse(responseBody);

                            string statut = json["statut"]?.ToString();

                            if (statut == "0")
                            {
                                service.title = "Succès";
                                service.detail = "Le lien de souscription a été régénéré.";
                                service.data = responseBody;
                            }
                            else
                            {
                                var erreur = json["errors"]?.FirstOrDefault();

                                service.title = erreur?["title"]?.ToString() ?? "Erreur PPGateway";

                                service.detail = erreur?["detail"]?.ToString()
                                                 ?? "Impossible de régénérer le lien.";
                            }
                        }
                        catch
                        {
                            service.title = response.IsSuccessStatusCode
                                ? "Réponse reçue"
                                : "Erreur API";

                            service.detail = responseBody;
                        }
                    }
                }
            }
            catch (TaskCanceledException)
            {
                service.status = 504;
                service.title = "Timeout";
                service.detail = "Le serveur PPGateway ne répond pas dans le délai imparti.";
            }
            catch (Exception ex)
            {
                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ex.Message;
            }

            return service;
        }



        public async Task<GeneraleRetour> ListerAttestationsAsync(string requestId)
        {
            var service = new GeneraleRetour();

            try
            {
                if (string.IsNullOrWhiteSpace(requestId))
                {
                    service.status = 400;
                    service.title = "Identifiant manquant";
                    service.detail = "Le numéro de demande est obligatoire.";
                    return service;
                }

                string url = $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}/attestations";

                using (var request = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            _paramData.token
                        );

                    request.Headers.Accept.Add(
                        new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json")
                    );

                    using (var response = await _client.SendAsync(request))
                    {
                        string responseBody = await response.Content.ReadAsStringAsync();

                        service.status = (int)response.StatusCode;
                        service.data = responseBody;

                        var json = Newtonsoft.Json.Linq.JObject.Parse(responseBody);

                        if (response.IsSuccessStatusCode)
                        {
                            service.title = "Succès";

                            bool available = json["available"]?.Value<bool>() ?? false;

                            service.detail = available
                                ? "Les attestations sont disponibles."
                                : "Aucune attestation n'a encore été éditée.";
                        }
                        else
                        {
                            var erreur = json["errors"]?.FirstOrDefault();

                            service.title = erreur?["title"]?.ToString()
                                            ?? "Erreur PPGateway";

                            service.detail = erreur?["detail"]?.ToString()
                                             ?? "Impossible de récupérer les attestations.";
                        }
                    }
                }
            }
            catch (TaskCanceledException)
            {
                service.status = 504;
                service.title = "Timeout";
                service.detail = "Le serveur PPGateway ne répond pas dans le délai imparti.";
            }
            catch (Newtonsoft.Json.JsonException ex)
            {
                service.status = 502;
                service.title = "Réponse invalide";
                service.detail = "La réponse reçue de PPGateway n'est pas un JSON valide : " + ex.Message;
            }
            catch (Exception ex)
            {
                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ex.Message;
            }

            return service;
        }


        public async Task<GeneraleRetour> ControlerPrimeAsync(string requestId, ControlePrimeRequest parametres = null)
        {
            var service = new GeneraleRetour();

            try
            {
                if (string.IsNullOrWhiteSpace(requestId))
                {
                    service.status = 400;
                    service.title = "Identifiant manquant";
                    service.detail = "Le request_id est obligatoire.";
                    return service;
                }

                string url =
                    $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}/prime";

                // La formule est facultative.
                var contenu = new
                {
                    formule = string.IsNullOrWhiteSpace(parametres?.Formule)
                        ? null
                        : parametres.Formule
                };

                string jsonContent = JsonConvert.SerializeObject(
                    contenu,
                    new JsonSerializerSettings
                    {
                        NullValueHandling = NullValueHandling.Ignore
                    }
                );

                using (var request = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            _paramData.token
                        );

                    request.Headers.Accept.Add(
                        new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue(
                            "application/json"
                        )
                    );

                    request.Content = new StringContent(
                        jsonContent,
                        System.Text.Encoding.UTF8,
                        "application/json"
                    );

                    using (var response = await _client.SendAsync(request))
                    {
                        string responseBody =
                            await response.Content.ReadAsStringAsync();

                        service.status = (int)response.StatusCode;
                        service.data = responseBody;

                        var json = Newtonsoft.Json.Linq.JObject.Parse(responseBody);

                        string statutMetier = json["status"]?.ToString();

                        if (response.IsSuccessStatusCode && statutMetier == "OK")
                        {
                            service.title = "Prime validée";
                            service.detail =
                                "Le contrôle de la prime est validé. Le devis est disponible.";
                        }
                        else if (statutMetier == "KO")
                        {
                            service.title = "Prime refusée";
                            service.detail =
                                json["errors"]?.FirstOrDefault()?["detail"]?.ToString()
                                ?? "Le contrôle de la prime a échoué.";
                        }
                        else if (statutMetier == "PENDING")
                        {
                            service.title = "Traitement en cours";
                            service.detail =
                                json["errors"]?.FirstOrDefault()?["detail"]?.ToString()
                                ?? "La lecture des pièces par eLink n'est pas terminée.";
                        }
                        else
                        {
                            var erreur = json["errors"]?.FirstOrDefault();

                            service.title =
                                erreur?["title"]?.ToString() ?? "Erreur PPGateway";

                            service.detail =
                                erreur?["detail"]?.ToString()
                                ?? "Impossible de contrôler la prime.";
                        }
                    }
                }
            }
            catch (TaskCanceledException)
            {
                service.status = 504;
                service.title = "Timeout";
                service.detail = "Le serveur PPGateway ne répond pas dans le délai imparti.";
            }
            catch (Newtonsoft.Json.JsonException ex)
            {
                service.status = 502;
                service.title = "Réponse invalide";
                service.detail = ex.Message;
            }
            catch (Exception ex)
            {
                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ex.Message;
            }

            return service;
        }




        public async Task<GeneraleRetour> OuvrirPaiementAsync(string requestId)
        {
            var service = new GeneraleRetour();

            try
            {
                if (string.IsNullOrWhiteSpace(requestId))
                {
                    service.status = 400;
                    service.title = "Identifiant manquant";
                    service.detail = "Le request_id est obligatoire.";
                    return service;
                }

                string url =
                    $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}/paiement";

                using (var request = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            _paramData.token
                        );

                    request.Headers.Accept.Add(
                        new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue(
                            "application/json"
                        )
                    );

                    // Aucun body JSON pour cet endpoint
                    using (var response = await _client.SendAsync(request))
                    {
                        string responseBody =
                            await response.Content.ReadAsStringAsync();

                        service.status = (int)response.StatusCode;
                        service.data = responseBody;

                        var json =
                            Newtonsoft.Json.Linq.JObject.Parse(responseBody);

                        if (response.IsSuccessStatusCode)
                        {
                            var paiement = 
                                JsonConvert.DeserializeObject<dynamic>(
                               // JsonConvert.DeserializeObject<OuvrirPaiementResponse>(
                                    responseBody
                                );

                            if (paiement != null &&
                                !string.IsNullOrWhiteSpace(paiement.PaymentLink))
                            {
                                service.title = "Paiement ouvert";
                                service.detail =
                                    "Le lien de paiement a été généré avec succès.";
                            }
                            else
                            {
                                service.status = 502;
                                service.title = "Lien de paiement indisponible";
                                service.detail =
                                    "La plateforme n'a pas retourné de lien de paiement valide.";
                            }
                        }
                        else
                        {
                            var erreur = json["errors"]?.FirstOrDefault();

                            service.title =
                                erreur?["title"]?.ToString()
                                ?? "Erreur PPGateway";

                            service.detail =
                                erreur?["detail"]?.ToString()
                                ?? "Impossible d'ouvrir le paiement.";
                        }
                    }
                }
            }
            catch (TaskCanceledException)
            {
                service.status = 504;
                service.title = "Timeout";
                service.detail =
                    "Le serveur PPGateway ne répond pas dans le délai imparti.";
            }
            catch (Newtonsoft.Json.JsonException ex)
            {
                service.status = 502;
                service.title = "Réponse invalide";
                service.detail = ex.Message;
            }
            catch (Exception ex)
            {
                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ex.Message;
            }

            return service;
        }

  


    
public async Task<GeneraleRetour> ConsulterReglementAsync(string requestId)
        {
            var service = new GeneraleRetour();

            try
            {
                if (string.IsNullOrWhiteSpace(requestId))
                {
                    service.status = 400;
                    service.title = "Identifiant manquant";
                    service.detail = "Le request_id est obligatoire.";
                    return service;
                }

                string url =
                    $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}/reglement";

                using (var request = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            _paramData.token
                        );

                    request.Headers.Accept.Add(
                        new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue(
                            "application/json"
                        )
                    );

                    using (var response = await _client.SendAsync(request))
                    {
                        string responseBody =
                            await response.Content.ReadAsStringAsync();

                        service.status = (int)response.StatusCode;
                        service.data = responseBody;

                        if (response.IsSuccessStatusCode)
                        {
                            service.title = "Consultation du règlement";

                            var json =
                                Newtonsoft.Json.Linq.JObject.Parse(responseBody);

                            bool paid =
                                json["payment"]?["paid"]?.Value<bool>() ?? false;

                            bool issued =
                                json["certificates"]?["issued"]?.Value<bool>() ?? false;

                            if (paid && issued)
                            {
                                service.detail =
                                    "Paiement confirmé et attestations éditées.";
                            }
                            else if (paid)
                            {
                                service.detail =
                                    "Paiement confirmé. Les attestations ne sont pas encore éditées.";
                            }
                            else
                            {
                                service.detail =
                                    "Le règlement n'est pas encore confirmé.";
                            }
                        }
                        else
                        {
                            var json =
                                Newtonsoft.Json.Linq.JObject.Parse(responseBody);

                            var erreur = json["errors"]?.FirstOrDefault();

                            service.title =
                                erreur?["title"]?.ToString() ?? "Erreur PPGateway";

                            service.detail =
                                erreur?["detail"]?.ToString()
                                ?? "Impossible de consulter le règlement.";
                        }
                    }
                }
            }
            catch (TaskCanceledException)
            {
                service.status = 504;
                service.title = "Timeout";
                service.detail = "Le serveur PPGateway ne répond pas.";
            }
            catch (Newtonsoft.Json.JsonException ex)
            {
                service.status = 502;
                service.title = "Réponse invalide";
                service.detail = ex.Message;
            }
            catch (Exception ex)
            {
                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ex.Message;
            }

            return service;
        }



    
public async Task<GeneraleRetour> SuivreStatutAsync(string requestId)
        {
            var service = new GeneraleRetour();

            try
            {
                if (string.IsNullOrWhiteSpace(requestId))
                {
                    service.status = 400;
                    service.title = "Identifiant manquant";
                    service.detail = "Le request_id est obligatoire.";
                    return service;
                }

                string url =
                    $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}/statut";

                using (var request = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            _paramData.token
                        );

                    request.Headers.Accept.Add(
                        new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue(
                            "application/json"
                        )
                    );

                    using (var response = await _client.SendAsync(request))
                    {
                        string responseBody =
                            await response.Content.ReadAsStringAsync();

                        service.status = (int)response.StatusCode;
                        service.data = responseBody;

                        var json =
                            Newtonsoft.Json.Linq.JObject.Parse(responseBody);

                        if (response.IsSuccessStatusCode)
                        {
                            service.title = "Suivi du statut";

                            string statut = json["status"]?.ToString();
                            string etape = json["current_step"]?.ToString();

                            int progression =
                                json["progress"]?.Value<int>() ?? 0;

                            bool termine =
                                json["completed"]?.Value<bool>() ?? false;

                            string prochaineAction =
                                json["next_action"]?["text"]?.ToString();

                            service.detail =
                                $"Statut : {statut} | " +
                                $"Étape : {etape} | " +
                                $"Progression : {progression}% | " +
                                $"Terminé : {(termine ? "Oui" : "Non")}";

                            if (!string.IsNullOrWhiteSpace(prochaineAction))
                            {
                                service.detail +=
                                    " | Action : " + prochaineAction;
                            }
                        }
                        else
                        {
                            var erreur = json["errors"]?.FirstOrDefault();

                            service.title =
                                erreur?["title"]?.ToString()
                                ?? "Erreur PPGateway";

                            service.detail =
                                erreur?["detail"]?.ToString()
                                ?? "Impossible de consulter le statut.";
                        }
                    }
                }
            }
            catch (TaskCanceledException)
            {
                service.status = 504;
                service.title = "Timeout";
                service.detail =
                    "Le serveur PPGateway ne répond pas dans le délai imparti.";
            }
            catch (Newtonsoft.Json.JsonException ex)
            {
                service.status = 502;
                service.title = "Réponse invalide";
                service.detail = ex.Message;
            }
            catch (Exception ex)
            {
                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ex.Message;
            }

            return service;
        }

    

    
public async Task<GeneraleRetour> CreerAvenantAsync( string requestId, AvenantRequest parametres)
        {
            var service = new GeneraleRetour();

            try
            {
                if (string.IsNullOrWhiteSpace(requestId))
                {
                    service.status = 400;
                    service.title = "Identifiant manquant";
                    service.detail = "Le request_id est obligatoire.";
                    return service;
                }

                if (parametres?.Donnees == null)
                {
                    service.status = 400;
                    service.title = "Données manquantes";
                    service.detail = "Les données de l'avenant sont obligatoires.";
                    return service;
                }

                string url =
                    $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}/avenants";

                string jsonContent =
                    Newtonsoft.Json.JsonConvert.SerializeObject(parametres.Donnees);

                using (var request = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            _paramData.token
                        );

                    request.Headers.Accept.Add(
                        new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue(
                            "application/json"
                        )
                    );

                    request.Content = new StringContent(
                        jsonContent,
                        System.Text.Encoding.UTF8,
                        "application/json"
                    );

                    using (var response = await _client.SendAsync(request))
                    {
                        string responseBody =
                            await response.Content.ReadAsStringAsync();

                        service.status = (int)response.StatusCode;
                        service.data = responseBody;

                        if (response.IsSuccessStatusCode)
                        {
                            service.title = "Demande d'avenant transmise";
                            service.detail =
                                "La demande de création d'avenant a été envoyée à PPGateway.";
                        }
                        else
                        {
                            var json =
                                Newtonsoft.Json.Linq.JObject.Parse(responseBody);

                            var erreur = json["errors"]?.FirstOrDefault();

                            service.title =
                                erreur?["title"]?.ToString()
                                ?? "Erreur PPGateway";

                            service.detail =
                                erreur?["detail"]?.ToString()
                                ?? "Impossible de créer l'avenant.";
                        }
                    }
                }
            }
            catch (TaskCanceledException)
            {
                service.status = 504;
                service.title = "Timeout";
                service.detail = "Le serveur PPGateway ne répond pas.";
            }
            catch (Newtonsoft.Json.JsonException ex)
            {
                service.status = 502;
                service.title = "Réponse invalide";
                service.detail = ex.Message;
            }
            catch (Exception ex)
            {
                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ex.Message;
            }

            return service;
        }

    }
    }
