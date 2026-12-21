namespace print_attestation.Services
{
    using System.Configuration;
    using Dtos.AsaciDto.Response;
    using Interface;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;
    using Newtonsoft.Json;

    public class GetAttestationBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<GetAttestationBackgroundService> _logger;
        private readonly IConfiguration _configuration;
        private TimeSpan _intervalle;

        public GetAttestationBackgroundService(IServiceScopeFactory scopeFactory, ILogger<GetAttestationBackgroundService> logger, IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Récupérer l'intervalle depuis la configuration
            var intervalSeconds = _configuration.GetValue("AppSettings:BackgroundServices:GetAttestationIntervalSeconds", 30);
            _intervalle = TimeSpan.FromSeconds(intervalSeconds);

            _logger.LogInformation("Service automatique de suivi des souscriptions démarré.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await TraiterDemandesAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur pendant le traitement automatique des demandes.");
                }

                try
                {
                    await Task.Delay(_intervalle, stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }

            _logger.LogInformation("Service automatique de suivi arrêté.");
        }

        private async Task TraiterDemandesAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var repository = scope.ServiceProvider.GetRequiredService<ISuiviSouscriptionRepository>();

            var serviceAsaci = scope.ServiceProvider.GetRequiredService<ServiceAsaci>();

            var demandes = await repository.GetDemandesARecupererAttestationAsync();

            _logger.LogDebug("{Nombre} demande(s) à contrôler.", demandes.Count);

            foreach (var requestId in demandes)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    await RecupererAttestationsAsync(requestId, serviceAsaci, repository, cancellationToken);
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur de suivi pour {RequestId}", requestId);
                }
            }
        }

        private async Task RecupererAttestationsAsync(string requestId, ServiceAsaci serviceAsaci, ISuiviSouscriptionRepository repository, CancellationToken cancellationToken)
        {
            _logger.LogDebug("Recherche des attestations pour {RequestId}", requestId);

            var retourAttestations = await serviceAsaci.ListerAttestationsAsync(requestId);

            cancellationToken.ThrowIfCancellationRequested();

            if (retourAttestations.status != 200 && retourAttestations.status != 201)
            {
                _logger.LogWarning(
                    "Erreur récupération attestations {RequestId} : {Detail}",
                    requestId,
                    retourAttestations.detail);

                return;
            }

            if (string.IsNullOrWhiteSpace(retourAttestations.data))
                return;

            try
            {
                var json = JsonConvert.DeserializeObject<VerificationAttestationResponse>(retourAttestations.data);

                if (json == null)
                {
                    _logger.LogWarning("Réponse JSON invalide ou vide pour {RequestId}", requestId);
                    return;
                }

                bool available = json.available;

                if (!available)
                {
                    _logger.LogDebug("Attestations pas encore disponibles : {RequestId}", requestId);
                    // La demande restera dans la liste à contrôler.
                    return;
                }


                // Enregistrement de la réponse complète
                await repository.MettreAJourEtapeAttestation(requestId, ETAPE_ATTESTATIONS.ETAPE_ATTESTATIONS_RECUPEREES, retourAttestations.data);

                _logger.LogDebug("Attestations récupérées et enregistrées : {RequestId}", requestId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur traitement attestations : {RequestId}", requestId);
            }
        }
    }
}
