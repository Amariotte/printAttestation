using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using print_attestation.Interface;

namespace print_attestation.Services
{
    public class InsertAttestationsRisquesWorkerService : BackgroundService
    {
        private readonly ILogger<InsertAttestationsRisquesWorkerService> _logger;
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly TimeSpan _delay = TimeSpan.FromSeconds(60); // Exécution toutes les 60 secondes

        public InsertAttestationsRisquesWorkerService(
            ILogger<InsertAttestationsRisquesWorkerService> logger,
            IServiceScopeFactory serviceScopeFactory)
        {
            _logger = logger;
            _serviceScopeFactory = serviceScopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("InsertAttestationsRisquesWorkerService démarré");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await TraiterInsertionsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors du traitement des insertions attestations risques");
                }

                await Task.Delay(_delay, stoppingToken);
            }

            _logger.LogInformation("InsertAttestationsRisquesWorkerService arrêté");
        }

        private async Task TraiterInsertionsAsync(CancellationToken cancellationToken)
        {
            using (var scope = _serviceScopeFactory.CreateScope())
            {
                var repository = scope.ServiceProvider.GetRequiredService<ISuiviSouscriptionRepository>();

                try
                {
                    _logger.LogDebug("Début du traitement InsertAttestationsRisques");

                    await repository.InsertAttestationsRisques();

                    _logger.LogDebug("Traitement InsertAttestationsRisques terminé avec succès");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erreur lors de l'insertion des attestations risques dans Oracle");
                    throw;
                }
            }
        }
    }
}
