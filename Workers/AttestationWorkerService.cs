namespace print_attestation.Workers
{
    using Dtos.AsaciDto.Response;
    using Interface;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Logging;
    using Newtonsoft.Json;
    using print_attestation.Services;
    using print_attestation.Tools;

    /// <summary>
    /// Service de travail consolidé pour :
    /// - Récupérer les attestations ASACI
    /// - Suivre les changements de statut ASACI
    /// </summary>
    public class AttestationWorkerService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<AttestationWorkerService> _logger;

        /// <summary>
        /// Intervalle de vérification (en secondes)
        /// </summary>
        private readonly TimeSpan _intervalleVerification = TimeSpan.FromSeconds(30);

        public AttestationWorkerService(
            IServiceScopeFactory scopeFactory,
            ILogger<AttestationWorkerService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Service de travail d'attestations démarré.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    // Traiter les demandes de suivi de statut
                    await TraiterSuiviStatutsAsync(stoppingToken);

                    // Traiter la récupération des attestations
                    await TraiterRecuperationAttestationsAsync(stoppingToken);

                    // Mise à des liens
                    await TraiterRecuperationAttestationsAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur pendant le traitement du service de travail.");
                }

                try
                {
                    await Task.Delay(_intervalleVerification, stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }

            _logger.LogInformation("Service de travail d'attestations arrêté.");
        }

        /// <summary>
        /// Traite les demandes de suivi de statut ASACI
        /// </summary>
        private async Task TraiterSuiviStatutsAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var repository = scope.ServiceProvider.GetRequiredService<ISuiviSouscriptionRepository>();
            var serviceAsaci = scope.ServiceProvider.GetRequiredService<ServiceAsaci>();

            var demandes = await repository.GetDemandesASuivreAsync();

            _logger.LogInformation("{Nombre} demande(s) de statut à contrôler.", demandes.Count);

            foreach (var demande in demandes)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                try
                {
                    if (string.IsNullOrWhiteSpace(demande.requestId))
                        continue;

                    _logger.LogInformation("Récupération du statut ASACI : {RequestId}", demande.requestId);

                    // Appel de l'API ASACI
                    var retour = await serviceAsaci.SuivreStatutAsync(demande.requestId);

                    if (retour == null || !Tools.RetourIsSucces(retour.status) || string.IsNullOrWhiteSpace(retour.data))
                    {
                        _logger.LogWarning(
                            "Aucun statut récupéré pour {RequestId}. Erreur : {Erreur}",
                            demande.requestId,
                            retour?.detail);

                        continue;
                    }

                    // Lecture du JSON retourné par ASACI
                    var json = JsonConvert.DeserializeObject<StatutDemandeResponseDto>(retour.data);

                    var statut = json?.status;

                    if (string.IsNullOrWhiteSpace(statut))
                    {
                        _logger.LogWarning("Statut absent dans la réponse ASACI : {RequestId}", demande.requestId);
                        continue;
                    }

                    // Mise à jour en base
                    await repository.MettreAJourStatutAsync(demande.requestId, statut, retour.data);

                    _logger.LogInformation("Statut actualisé : {RequestId} => {Statut}", demande.requestId, statut);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur de suivi pour la demande {RequestId}", demande.requestId);
                }
            }
        }

        /// <summary>
        /// Traite la récupération des attestations
        /// </summary>
        private async Task TraiterRecuperationAttestationsAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var repository = scope.ServiceProvider.GetRequiredService<ISuiviSouscriptionRepository>();
            var serviceAsaci = scope.ServiceProvider.GetRequiredService<ServiceAsaci>();

            var demandes = await repository.GetDemandesARecupererAttestationAsync();

            _logger.LogInformation("{Nombre} demande(s) d'attestation à contrôler.", demandes.Count);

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

        /// <summary>
        /// Récupère les attestations pour une demande spécifique
        /// </summary>
        private async Task RecupererAttestationsAsync( string requestId,  ServiceAsaci serviceAsaci,ISuiviSouscriptionRepository repository,    CancellationToken cancellationToken)
        {
            _logger.LogInformation("Recherche des attestations pour {RequestId}", requestId);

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

                bool available = json?.available ?? false;

                if (!available)
                {
                    _logger.LogInformation("Attestations pas encore disponibles : {RequestId}", requestId);
                    // La demande restera dans la liste à contrôler.
                    return;
                }

                // Enregistrement de la réponse complète
                await repository.EnregistrerAttestationsAsync(requestId, json?.certificates ?? []);

                _logger.LogInformation("Attestations récupérées et enregistrées : {RequestId}", requestId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur traitement attestations : {RequestId}", requestId);
            }
        }
    }
}
