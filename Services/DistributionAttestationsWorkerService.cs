using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using print_attestation.Enum;
using print_attestation.Interface;

namespace print_attestation.Services
{
    /// <summary>
    /// Service de travail pour distribuer les attestations aux lignes de requête.
    /// Récupère les attestations disponibles et les associe aux lignes correspondantes.
    /// </summary>
    public class DistributionAttestationsWorkerService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<DistributionAttestationsWorkerService> _logger;
        private readonly TimeSpan _intervalleVerification = TimeSpan.FromSeconds(60);

        public DistributionAttestationsWorkerService(
            IServiceScopeFactory scopeFactory,
            ILogger<DistributionAttestationsWorkerService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Service de distribution des attestations démarré.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await TraiterDistributionAttestationsAsync(stoppingToken);

                    await Task.Delay(_intervalleVerification, stoppingToken);
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la distribution des attestations.");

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
            }

            _logger.LogInformation("Service de distribution des attestations arrêté.");
        }

        /// <summary>
        /// Traite la distribution des attestations aux lignes de requête.
        /// Récupère les demandes qui ont des attestations disponibles et met à jour les lignes correspondantes.
        /// </summary>
        private async Task TraiterDistributionAttestationsAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var repository = scope.ServiceProvider.GetRequiredService<ISuiviSouscriptionRepository>();

            // Récupérer les demandes qui ont des attestations à distribuer
            var demandesADistribuer = await repository.GetDemandesADistribuerAttestationAsync();

            if (demandesADistribuer == null || demandesADistribuer.Count == 0)
            {
                _logger.LogDebug("Aucune attestation à distribuer.");
                return;
            }

            _logger.LogDebug("{Nombre} demande(s) d'attestations à distribuer.", demandesADistribuer.Count);

            foreach (var requestId in demandesADistribuer)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    // Mettre à jour l'étape d'attestation pour cette demande
                    // Les données sont stockées en JSON lors de la récupération
                    await repository.MettreAJourEtapeAttestation(
                        requestId,
                        ETAPE_ATTESTATIONS.ETAPE_ATTESTATIONS_DISTRIBUES,
                        string.Empty); // Les données d'attestations sont déjà enregistrées

                    _logger.LogDebug("Attestations distribuées pour la demande : {RequestId}", requestId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de la distribution des attestations pour {RequestId}", requestId);
                }
            }
        }
    }
}
