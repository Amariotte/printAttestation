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
                // Génération de la clé d'idempotence

                // Création de la requête HTTP
                using (var httpRequest = new HttpRequestMessage(
                    HttpMethod.Post,
                    "souscriptions/old"))
                {
                    // Bearer Token
                    httpRequest.Headers.Authorization = new AuthenticationHeaderValue( "Bearer", _paramData.token);

                    // Clé d'idempotence
                    httpRequest.Headers.Add( "Idempotency-Key", idempotencyKey);

                    // Accept JSON
                    httpRequest.Headers.Accept.Add( new MediaTypeWithQualityHeaderValue("application/json") );

                    // Corps JSON
                    httpRequest.Content = new StringContent(
                        JsonConvert.SerializeObject(request),
                        Encoding.UTF8,
                        "application/json"
                    );

                    // Envoi de la requête
                    using (var response = await _client.SendAsync(httpRequest))
                    {
                        var content = await response.Content.ReadAsStringAsync();

                        service.status = (int)response.StatusCode;

                        // CAS 1 : Erreur HTTP 422
                        if ((int)response.StatusCode == 422)
                        {
                            service.title = "Erreur de validation";

                            var resultat =
                                JsonConvert.DeserializeObject<GeneraleRetourErreurAsaci>(content);

                            service.detail = resultat?.errors != null
                                ? string.Join(" | ",
                                    resultat.errors.Select(e => e.detail))
                                : "Les données de la souscription sont invalides.";

                            _logger.LogWarning(
                                "Erreur validation API ASACI : {Content}",
                                service.detail
                            );

                            return service;
                        }

                        // CAS 2 : Autres erreurs HTTP
                        if (!response.IsSuccessStatusCode)
                        {
                            service.title = "Erreur API ASACI";
                            service.detail = content;

                            _logger.LogError(
                                "Erreur création souscription : {StatusCode} - {Content}",
                                (int)response.StatusCode,
                                content
                            );

                            return service;
                        }

                    
                        // CAS 3 : Succès
                        service.data = content;
                        service.title = "Souscription envoyée avec succès";
                        service.detail = "La demande a été transmise à ASACI.";

                        return service;
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erreur lors de la création de la souscription."
                );

                service.status = 500;
                service.title = "Erreur interne";
                service.detail = ex.Message;

                return service;
            }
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

                string url =
                    $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}";

                using var httpRequest = new HttpRequestMessage(
                    HttpMethod.Get, url);

                httpRequest.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue(
                        "Bearer",
                        _paramData.urlGateway);

                httpRequest.Headers.Accept.Add(
                    new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue(
                        "application/json"));

                _logger.LogInformation(
                    "Consultation de la demande ASACI : {RequestId}",
                    requestId);

                using HttpResponseMessage response =
                    await _client.SendAsync(httpRequest);

                string responseBody =
                    await response.Content.ReadAsStringAsync();

                service.status = (int)response.StatusCode;
                service.data = responseBody;

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Demande PPGateway consultée avec succès : {RequestId}",
                        requestId);

                    return service;
                }

                // Traitement des erreurs retournées par PPGateway
                try
                {
                    var errorResponse =
                        JsonConvert.DeserializeObject<dynamic>(responseBody);

                    if (errorResponse?.errors != null &&
                        errorResponse.errors.Count > 0)
                    {
                        var firstError = errorResponse.errors[0];

                        service.title =
                            firstError.title?.ToString() ?? "Erreur PPGateway";

                        service.detail =
                            firstError.detail?.ToString() ?? responseBody;
                    }
                    else
                    {
                        service.title = "Erreur PPGateway";
                        service.detail = responseBody;
                    }
                }
                catch
                {
                    service.title = "Erreur PPGateway";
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
                    service.detail = "Le numéro de demande est obligatoire.";
                    return service;
                }

                string url = $"{_paramData.urlGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}/lien";

                using (var request = new HttpRequestMessage(HttpMethod.Post, url))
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

                        // Vérification du statut métier PPGateway
                        try
                        {
                            var json = Newtonsoft.Json.Linq.JObject.Parse(responseBody);

                            string statut = json["statut"]?.ToString();

                            if (statut == "0")
                            {
                                service.title = "Succès";
                                service.detail = "Le lien de souscription a été régénéré.";
                            }
                            else
                            {
                                var erreur = json["errors"]?.FirstOrDefault();

                                service.title = erreur?["title"]?.ToString()
                                                ?? "Erreur PPGateway";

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
                                JsonConvert.DeserializeObject<OuvrirPaiementResponse>(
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
                    $"{_paramData.UrlPPGateway.TrimEnd('/')}/souscriptions/{Uri.EscapeDataString(requestId)}/statut";

                using (var request = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    request.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer",
                            _paramData.TokenPPGateway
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
